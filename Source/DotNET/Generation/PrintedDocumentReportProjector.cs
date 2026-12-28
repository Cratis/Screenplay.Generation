// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;

namespace Cratis.Screenplay.Generation;

/// <summary>
/// Projects what another generator read, printed and reported to a report.
/// </summary>
internal sealed class PrintedDocumentReportProjector
{
    readonly PrintedDocumentReportInput _input;
    readonly GenerationReportProjection? _projection;
    readonly ImmutableArray<GenerationFact> _facts;
    readonly ImmutableArray<PrintedDocumentDiagnostic> _diagnostics;
    readonly ILookup<string, PrintedDeclarationLink> _links;
    readonly HashSet<string> _provenanceOnly;
    readonly ILookup<string, GenerationDiagnosticOutcome?> _outcomes;
    readonly ImmutableArray<GenerationDiagnostic>.Builder _refusals = ImmutableArray.CreateBuilder<GenerationDiagnostic>();

    /// <summary>
    /// Initializes a new instance of the <see cref="PrintedDocumentReportProjector"/> class.
    /// </summary>
    /// <param name="input">What the generator read, printed and reported.</param>
    /// <param name="projection">The projection of the document, or null when it is not verified.</param>
    public PrintedDocumentReportProjector(PrintedDocumentReportInput input, GenerationReportProjection? projection)
    {
        _input = input;
        _projection = projection;
        _facts = OrEmpty(input.Facts);
        _diagnostics = OrEmpty(input.Diagnostics);
        _links = OrEmpty(input.Links).ToLookup(link => link.Fact.Value, StringComparer.Ordinal);
        _provenanceOnly = OrEmpty(input.ProvenanceOnly).Select(fact => fact.Value).ToHashSet(StringComparer.Ordinal);
        _outcomes = _diagnostics
            .SelectMany(entry => entry.Diagnostic.Facts.Select(fact => (Fact: fact.Value, entry.Diagnostic.Outcome)))
            .ToLookup(entry => entry.Fact, entry => entry.Outcome, StringComparer.Ordinal);
    }

    /// <summary>
    /// Projects the report.
    /// </summary>
    /// <param name="verificationDiagnostics">The diagnostics of verification.</param>
    /// <returns>The report, or every reason it was refused.</returns>
    public PrintedDocumentReportResult Project(ImmutableArray<GenerationDiagnostic> verificationDiagnostics)
    {
        RefuseInvalidInput();
        ImmutableArray<GenerationReportFact> facts = [.. _facts.Select(Fact)];
        var purposes = facts.ToLookup(fact => fact.Id, fact => fact.Purpose, StringComparer.Ordinal);
        var emission = GenerationReportProjector.Emit(
            new()
            {
                Adapters =
                [
                    GenerationReportProjector.Adapter(new()
                    {
                        Considered = true,
                        Probed = false,
                        Executed = true,
                        Descriptor = _input.Adapter,
                        Probe = new AdapterProbeNotRun(),
                        Execution = new AdapterExecutionNotRun(),
                        Disposition = AdapterRunDisposition.Admitted
                    })
                ],
                Facts = facts,
                Fingerprints = GenerationReportProjector.Placeholders(_projection is not null)
            },
            _projection ?? GenerationReportProjection.Unverified,
            [
                .. _diagnostics.Select(entry => GenerationReportProjector.Observe(entry.Diagnostic with { Lineage = null }, Producer(entry.Stage), purposes)),
                .. verificationDiagnostics.Select(diagnostic =>
                    GenerationReportProjector.Observe(diagnostic, Producer(GenerationReportStage.Verification), purposes)),
                .. _facts.Where(fact => !IsExplained(fact.Id.Value)).Select(fact =>
                    GenerationReportProjector.Observe(Unexplained(fact), Producer(GenerationReportStage.Disposition), purposes))
            ],
            _input.Source ?? string.Empty,
            GenerationReportFormat.Printed(_input.Source is not null),
            _refusals);
        return new()
        {
            Report = emission.Report is { } report ? Printed(report) : null,
            CanonicalBytes = emission.CanonicalBytes,
            ReportBytes = emission.ReportBytes,
            Producer = GenerationReportProjector.Producer,
            Refusals = emission.Refusals,
            Presentation = emission.Presentation
        };
    }

    static ImmutableArray<T> OrEmpty<T>(ImmutableArray<T> items) => items.IsDefault ? [] : items;

    // A lone surrogate has no UTF-8 form, so the fingerprint would be that of other text.
    static bool HasExactBytes(string source)
    {
        for (var index = 0; index < source.Length; index++)
        {
            if (char.IsSurrogate(source[index]) && !char.IsSurrogatePair(source, index++))
            {
                return false;
            }
        }

        return true;
    }

    static bool IsAddress(PrintedDeclarationLink link) =>
        link is { Kind: not null, Name: not null, Path.IsDefault: false } && !link.Path.Contains(null!);

    static bool IsSameTarget(PrintedDeclarationLink left, PrintedDeclarationLink right) =>
        left.Kind == right.Kind && left.Name == right.Name && left.Path.AsSpan().SequenceEqual(right.Path.AsSpan());

    // Omission ids are normalized, so declarations with different exact names can share one.
    static bool SharesOmission(GenerationReportDeclaration target, GenerationReportProjection projection) =>
        target.IsOmitted && projection.Declarations.Count(declaration => declaration.IsOmitted && declaration.Id == target.Id) > 1;

    static bool IsAt(GenerationReportDeclaration declaration, PrintedDeclarationLink link) =>
        declaration.Address.Length == link.Path.Length + 1 &&
        declaration.Address[^1] == link.Name &&
        declaration.Address.AsSpan()[..^1].SequenceEqual(link.Path.AsSpan());

    static GenerationDiagnostic Unexplained(GenerationFact fact) => new()
    {
        Code = GenerationDiagnosticCodes.UnexplainedReportFact,
        Severity = GenerationDiagnosticSeverity.Warning,
        Outcome = GenerationDiagnosticOutcome.Unknown,
        Message = $"Nothing says what happened to fact '{fact.Id.Value}': it has no link, no diagnostic with an outcome and is not listed as provenance only",
        Subject = fact.Subject,
        Facts = [fact.Id]
    };

    PrintedDocumentReport Printed(GenerationReport report) => new()
    {
        Adapters = report.Adapters,
        Facts = report.Facts,
        Fingerprints = new()
        {
            GeneratedSource = _input.Source is null ? null : report.Fingerprints.GeneratedSource,
            Realization = report.Fingerprints.Realization,
            Semantic = report.Fingerprints.Semantic
        },
        Meaning = report.Meaning,
        Observations = report.Observations,
        Omissions = report.Omissions,
        Projects = report.Projects
    };

    GenerationReportProducerReference Producer(GenerationReportStage stage) => new()
    {
        Adapter = stage is GenerationReportStage.Probe or GenerationReportStage.Execution or GenerationReportStage.Contribution or GenerationReportStage.Admission
            ? GenerationReportProjector.Identity(_input.Adapter.Identity)
            : null,
        Stage = stage
    };

    void RefuseInvalidInput()
    {
        if (_input.Source is { } source && !HasExactBytes(source))
        {
            Refuse(GenerationDiagnosticCodes.UnsafeReportValue, "source");
        }

        if (_diagnostics.Any(entry => entry.Diagnostic.Lineage is not null))
        {
            Refuse(GenerationDiagnosticCodes.UnclassifiedReportValue, "diagnostics.lineage");
        }

        var known = _facts.Select(fact => fact.Id.Value).ToHashSet(StringComparer.Ordinal);
        foreach (var fact in _links.Select(links => links.Key).Where(fact => !known.Contains(fact)))
        {
            Refuse(GenerationDiagnosticCodes.UnresolvedReportLink, "links.fact", fact);
        }

        foreach (var fact in _provenanceOnly.Where(fact => !known.Contains(fact)))
        {
            Refuse(GenerationDiagnosticCodes.UnresolvedReportLink, "provenanceOnly", fact);
        }
    }

    GenerationReportFact Fact(GenerationFact fact)
    {
        var id = fact.Id.Value;
        var link = Link(id);
        var target = link is not null && _projection is not null ? Resolve(link, _projection) : null;
        var projected = GenerationReportProjector.Fact(
            new() { Fact = fact, Disposition = Disposition(id, link is not null) },
            new() { Adapter = GenerationReportProjector.Identity(_input.Adapter.Identity) },
            GenerationReportFactOrigin.Direct,
            target is { IsOmitted: false } ? [target.Id] : [],
            _refusals);
        return projected with { Omission = target is { IsOmitted: true } ? target.Id : null };
    }

    PrintedDeclarationLink? Link(string fact)
    {
        PrintedDeclarationLink[] links = [.. _links[fact]];
        if (links.Length == 0)
        {
            return null;
        }

        if (!links.All(IsAddress))
        {
            Refuse(GenerationDiagnosticCodes.UnclassifiedReportValue, "links", fact);
        }
        else if (links.Skip(1).Any(link => !IsSameTarget(link, links[0])))
        {
            Refuse(GenerationDiagnosticCodes.DuplicateReportIdentity, "links", fact);
        }
        else
        {
            if (_provenanceOnly.Contains(fact))
            {
                Refuse(GenerationDiagnosticCodes.UnclassifiedReportValue, "provenanceOnly", fact);
            }

            return links[0];
        }

        return null;
    }

    GenerationReportDeclaration? Resolve(PrintedDeclarationLink link, GenerationReportProjection projection)
    {
        GenerationReportDeclaration[] atAddress = [.. projection.Declarations.Where(declaration => IsAt(declaration, link))];
        GenerationReportDeclaration[] targets = [.. atAddress.Where(declaration => declaration.Kind == link.Kind)];
        switch (targets.Length)
        {
            case 1 when !SharesOmission(targets[0], projection):
                return targets[0];
            case 0:
                Refuse(GenerationDiagnosticCodes.UnresolvedReportLink, atAddress.Length == 0 ? "links" : "links.kind", link.Fact.Value);
                return null;
            default:
                Refuse(GenerationDiagnosticCodes.DuplicateReportIdentity, "links", link.Fact.Value);
                return null;
        }
    }

    GenerationFactDisposition Disposition(string fact, bool isLinked)
    {
        if (isLinked)
        {
            return _projection is null ? GenerationFactDisposition.Conflicted : GenerationFactDisposition.Lowered;
        }

        var outcomes = _outcomes[fact].ToHashSet();
        if (outcomes.Contains(GenerationDiagnosticOutcome.Unsupported))
        {
            return GenerationFactDisposition.OmittedWithDiagnostic;
        }

        if (outcomes.Contains(GenerationDiagnosticOutcome.Conflict) || outcomes.Contains(GenerationDiagnosticOutcome.Unknown))
        {
            return GenerationFactDisposition.Conflicted;
        }

        return _provenanceOnly.Contains(fact) ? GenerationFactDisposition.ProvenanceOnly : GenerationFactDisposition.Conflicted;
    }

    // A fact without an id cannot be named, and the report is refused for it.
    bool IsExplained(string? fact) =>
        fact is null || _links.Contains(fact) || _provenanceOnly.Contains(fact) || _outcomes[fact].Any(outcome => outcome is not null);

    void Refuse(string code, string member, string? fact = null) => _refusals.Add(GenerationReportValidator.Refusal(code, member, fact));
}
