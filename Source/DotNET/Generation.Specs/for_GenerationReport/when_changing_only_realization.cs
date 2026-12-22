// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_GenerationReport;

public class when_changing_only_realization : given.a_report_fixture
{
    GenerationReportResult _original = null!;
    Dictionary<string, GenerationReportResult> _changed = null!;

    void Because()
    {
        _original = Report(Realized());
        _changed = new(StringComparer.Ordinal)
        {
            ["evidence-line"] = Report(Realized(line: 6)),
            ["fact-id"] = Report(Realized(id: "legacy-x")),
            ["adapter-version"] = Report(UpdatedAdapter()),
            ["realization-fact"] = Report(WithRealizationFact())
        };
    }

    [Theory]
    [InlineData("evidence-line")]
    [InlineData("fact-id")]
    [InlineData("adapter-version")]
    [InlineData("realization-fact")]
    void should_change_the_realization_fingerprint(string change) =>
        (_changed[change].Report!.Fingerprints.Realization != _original.Report!.Fingerprints.Realization).ShouldBeTrue();

    [Theory]
    [InlineData("evidence-line")]
    [InlineData("fact-id")]
    [InlineData("adapter-version")]
    [InlineData("realization-fact")]
    void should_keep_the_generated_source_fingerprint(string change) =>
        _changed[change].Report!.Fingerprints.GeneratedSource.ShouldEqual(_original.Report!.Fingerprints.GeneratedSource);

    [Theory]
    [InlineData("evidence-line")]
    [InlineData("fact-id")]
    [InlineData("adapter-version")]
    [InlineData("realization-fact")]
    void should_keep_the_meaning_and_semantic_fingerprint(string change) =>
        (Meaning(_changed[change]).GetRawText(), Semantic(_changed[change])).ShouldEqual((Meaning(_original).GetRawText(), Semantic(_original)));

    AdapterRunSnapshot UpdatedAdapter()
    {
        var alternate = Adapter with { Version = "2.0.0" };
        return Snapshot(Completed(alternate,
            [.. Realized().Facts.Select(record => record.Fact with { Evidence = record.Fact.Evidence with { Adapter = alternate } })],
            [ContributionNote with { Facts = [new FactId { Value = "event:AccountOpened" }] }]));
    }

    AdapterRunSnapshot WithRealizationFact()
    {
        var snapshot = Realized();
        var extra = (ArtifactFact)LegacyDocument("legacy-extra", Document)[0];
        extra = extra with
        {
            Subject = SubjectOf("LegacyStatement"),
            Definition = extra.Definition with { Key = extra.Definition.Key with { Subject = SubjectOf("LegacyStatement") }, Name = "LegacyStatement" }
        };
        return Snapshot(Completed(
            Adapter,
            [.. snapshot.Facts.Select(record => record.Fact), extra],
            [ContributionNote with { Facts = [new FactId { Value = "event:AccountOpened" }] }]));
    }
}
