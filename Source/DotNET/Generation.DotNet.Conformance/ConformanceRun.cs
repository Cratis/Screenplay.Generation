// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using System.Globalization;
using Cratis.Screenplay.Conformance;

namespace Cratis.Screenplay.Generation.DotNet.Conformance;

sealed class ConformanceRun(ImmutableArray<DotNetAdapterRegistration> roster, Version hostVersion)
{
    readonly List<AdapterConformanceFailure> _failures = [];
    readonly Dictionary<string, bool> _adapterCoverage = [];
    int _compared;

    public AdapterConformanceResult Check(AdapterConformanceFixture[] fixtures)
    {
        var duplicates = fixtures.GroupBy(fixture => fixture.Name, StringComparer.Ordinal)
            .Where(group => group.Skip(1).Any()).Select(group => group.Key).ToHashSet(StringComparer.Ordinal);
        foreach (var fixture in fixtures)
        {
            CheckFixture(fixture, duplicates.Contains(fixture.Name));
        }

        foreach (var adapter in _adapterCoverage.Where(entry => !entry.Value).Select(entry => entry.Key).Order(StringComparer.Ordinal))
        {
            AddFailure(null, AdapterConformanceFailureKind.AdapterNotApplicable, $"Adapter '{adapter}' did not apply to any fixture.");
        }

        return new() { ComparedFixtures = _compared, Failures = [.. _failures] };
    }

    static string? Validate(AdapterConformanceFixture fixture, bool duplicate)
    {
        if (string.IsNullOrWhiteSpace(fixture.Name))
        {
            return "Supply a fixture name.";
        }

        if (duplicate)
        {
            return "The fixture name is used more than once.";
        }

        if (fixture.Projects.IsDefaultOrEmpty)
        {
            return "Supply at least one source project.";
        }

        return string.IsNullOrWhiteSpace(fixture.ExpectedScreenplay) ? "Supply the expected Screenplay source." : null;
    }

    static string DescribeDiagnostic(GenerationDiagnostic diagnostic) => diagnostic.Source is { } source
        ? string.Create(CultureInfo.InvariantCulture, $"{diagnostic.Code} at {source.Path}:{source.StartLine}:{source.StartColumn}: {diagnostic.Message}")
        : $"{diagnostic.Code}: {diagnostic.Message}";

    void CheckFixture(AdapterConformanceFixture fixture, bool duplicate)
    {
        var name = fixture.Name;
        var problem = Validate(fixture, duplicate);
        if (problem is not null)
        {
            AddFailure(name, AdapterConformanceFailureKind.InvalidFixture, problem);
            return;
        }

        if (!ConformanceModels.TryCompile(name, fixture.ExpectedScreenplay, out var expected, out problem))
        {
            AddFailure(name, AdapterConformanceFailureKind.InvalidFixture, $"Expected Screenplay is invalid. {problem}");
            return;
        }

        if (!TryGenerate(fixture, out var snapshot, out var definition))
        {
            return;
        }

        CheckDiagnostics(fixture, snapshot.Diagnostics.Concat(definition.Diagnostics));
        CompareModels(name, expected, definition.Source);
    }

    bool TryGenerate(
        AdapterConformanceFixture fixture,
        out AdapterRunSnapshot snapshot,
        out GeneratedScreenplayDefinition definition)
    {
        snapshot = null!;
        definition = null!;
        try
        {
            snapshot = DotNetAdapterRunner.Run(roster, new DotNetAnalysisContext(fixture.Projects), fixture.AdapterOptions, hostVersion);
            if (!CheckAdapters(fixture.Name, snapshot.Adapters))
            {
                return false;
            }

            definition = new ScreenplayDefinitionGenerator().Generate(snapshot, new() { Domain = fixture.Domain });
            return true;
        }
        catch (Exception exception)
        {
            AddFailure(fixture.Name, AdapterConformanceFailureKind.AdapterFailed, $"Generation failed with {exception.GetType().Name}: {exception.Message}");
            return false;
        }
    }

    bool CheckAdapters(string fixture, ImmutableArray<AdapterRunRecord> records)
    {
        var failureCount = _failures.Count;
        var admitted = false;
        foreach (var record in records)
        {
            admitted |= CheckAdapter(fixture, record);
        }

        if (!admitted && _failures.Count == failureCount)
        {
            AddFailure(fixture, AdapterConformanceFailureKind.AdapterNotApplicable, "No roster adapter applied to this fixture.");
        }

        return admitted && _failures.Count == failureCount;
    }

    bool CheckAdapter(string fixture, AdapterRunRecord record)
    {
        var adapter = record.Descriptor.Identity.Id;
        if (record.Disposition == AdapterRunDisposition.NotApplicable)
        {
            _adapterCoverage.TryAdd(adapter, false);
            return false;
        }

        _adapterCoverage[adapter] = true;
        if (record.Disposition == AdapterRunDisposition.Admitted)
        {
            return true;
        }

        AddAdapterFailure(fixture, record, adapter);
        return false;
    }

    void AddAdapterFailure(string fixture, AdapterRunRecord record, string adapter)
    {
        var diagnostics = record.Probe is AdapterProbeBlocked blocked
            ? blocked.Diagnostics.Concat(record.Execution.Diagnostics)
            : record.Execution.Diagnostics;
        var details = string.Join(' ', diagnostics.Distinct().Select(DescribeDiagnostic));
        var refused = record.Disposition == AdapterRunDisposition.Blocked;
        var problem = refused ? "was blocked" : "did not complete";
        AddFailure(
            fixture,
            refused ? AdapterConformanceFailureKind.AdapterRefused : AdapterConformanceFailureKind.AdapterFailed,
            $"Adapter '{adapter}' {problem}. {details}".TrimEnd());
    }

    void CheckDiagnostics(AdapterConformanceFixture fixture, IEnumerable<GenerationDiagnostic> diagnostics)
    {
        var expected = fixture.ExpectedDiagnostics.IsDefault ? [] : fixture.ExpectedDiagnostics;
        var byCode = diagnostics.ToLookup(diagnostic => diagnostic.Code, StringComparer.Ordinal);
        foreach (var code in expected.Distinct(StringComparer.Ordinal).Where(code => !byCode.Contains(code)))
        {
            AddFailure(fixture.Name, AdapterConformanceFailureKind.MissingDiagnostic, $"Expected diagnostic '{code}' was not reported.");
        }

        var unexpected = byCode.Where(group => !expected.Contains(group.Key, StringComparer.Ordinal))
            .SelectMany(group => group.Where(diagnostic => diagnostic.Severity is GenerationDiagnosticSeverity.Warning or GenerationDiagnosticSeverity.Error).Take(1));
        foreach (var diagnostic in unexpected)
        {
            AddFailure(fixture.Name, AdapterConformanceFailureKind.UnexpectedDiagnostic, $"Unexpected diagnostic: {DescribeDiagnostic(diagnostic)}");
        }
    }

    void CompareModels(string fixture, CompiledConformanceModel expected, string source)
    {
        if (!ConformanceModels.TryCompile(fixture, source, out var actual, out var problem))
        {
            AddFailure(fixture, AdapterConformanceFailureKind.InvalidGeneratedModel, $"Generated Screenplay is invalid. {problem}");
            return;
        }

        _compared++;
        foreach (var difference in SemanticModelEquivalence.Compare(expected.Model, actual.Model).Differences)
        {
            AddFailure(
                fixture,
                AdapterConformanceFailureKind.ModelDifference,
                $"{difference.Path}: expected {difference.Expected ?? "missing"}, actual {difference.Actual ?? "missing"}.");
        }

        foreach (var difference in ConformanceOmissions.Compare(expected.Omissions, actual.Omissions))
        {
            AddFailure(fixture, AdapterConformanceFailureKind.ModelDifference, difference);
        }
    }

    void AddFailure(string? fixture, AdapterConformanceFailureKind kind, string message) =>
        _failures.Add(new() { Fixture = fixture, Kind = kind, Message = message });
}
