// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_GenerationReport;

public class when_identities_are_unsafe : given.a_report_fixture
{
    Dictionary<string, (GenerationReportResult Report, GeneratedScreenplayDefinition Definition)> _outcomes = null!;

    void Because()
    {
        var artifact = (ArtifactFact)LegacyDocument("legacy-1", Document)[0];
        var subject = new SubjectId { Value = "Shop:Cafe\u0301" };
        var other = new AdapterIdentity { Id = "adapter:other", Version = "1.0.0" };
        var snapshots = new Dictionary<string, AdapterRunSnapshot>(StringComparer.Ordinal)
        {
            ["rooted-file"] = WithFile(artifact, "/abs/Student.cs"),
            ["parent-file"] = WithFile(artifact, "../Student.cs"),
            ["non-nfc-subject"] = Snapshot(Completed(Adapter, [artifact with
            {
                Subject = subject,
                Definition = artifact.Definition with { Key = artifact.Definition.Key with { Subject = subject } }
            }])),
            ["duplicate-fact-across-adapters"] = Snapshot(Completed(Adapter, [artifact]), Completed(other, [artifact with { Evidence = artifact.Evidence with { Adapter = other } }]))
        };
        _outcomes = snapshots.ToDictionary(entry => entry.Key, entry => Outcome(entry.Value with { Diagnostics = [ContributionNote] }), StringComparer.Ordinal);
    }

    [Theory]
    [InlineData("rooted-file", GenerationDiagnosticCodes.UnsafeReportValue)]
    [InlineData("parent-file", GenerationDiagnosticCodes.UnsafeReportValue)]
    [InlineData("non-nfc-subject", GenerationDiagnosticCodes.UnsafeReportValue)]
    [InlineData("duplicate-fact-across-adapters", GenerationDiagnosticCodes.DuplicateReportIdentity)]
    void should_refuse_with(string fixture, string code) => _outcomes[fixture].Report.Refusals.Any(refusal => refusal.Code == code).ShouldBeTrue();

    [Theory]
    [InlineData("rooted-file")]
    [InlineData("parent-file")]
    [InlineData("non-nfc-subject")]
    [InlineData("duplicate-fact-across-adapters")]
    void should_return_no_report_or_bytes(string fixture) =>
        (_outcomes[fixture].Report is { Report: null, CanonicalBytes.IsEmpty: true, ReportBytes: null }).ShouldBeTrue();

    [Theory]
    [InlineData("rooted-file")]
    [InlineData("parent-file")]
    [InlineData("non-nfc-subject")]
    [InlineData("duplicate-fact-across-adapters")]
    void should_return_no_presentation(string fixture) => _outcomes[fixture].Report.Presentation.ShouldBeEmpty();

    [Theory]
    [InlineData("rooted-file")]
    [InlineData("parent-file")]
    [InlineData("non-nfc-subject")]
    [InlineData("duplicate-fact-across-adapters")]
    void should_return_the_unchanged_definition(string fixture)
    {
        var outcome = _outcomes[fixture];
        ProjectionOf(outcome.Report.Definition).ShouldEqual(ProjectionOf(outcome.Definition));
    }

    (GenerationReportResult Report, GeneratedScreenplayDefinition Definition) Outcome(AdapterRunSnapshot snapshot) =>
        (Report(snapshot), Generator.Generate(snapshot, Options));

    AdapterRunSnapshot WithFile(ArtifactFact artifact, string file) =>
        Snapshot(Completed(Adapter, [artifact with { Definition = artifact.Definition with { File = file } }]));

    static (string Source, string Diagnostics) ProjectionOf(GeneratedScreenplayDefinition definition) =>
        (definition.Source, AdapterRunProjection(definition.Diagnostics));
}
