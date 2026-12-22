// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_GenerationReport;

public class when_projecting_mixed_slice_lineage : for_ScreenplayDefinitionGenerator.given.mixed_slice_generation
{
    const string NormalizationRule = "cratis.screenplay.mixed-slice-placement";
    const string WriteFallback = "Placement/WriteFallback.cs";
    const string ViewFallback = "Placement/ViewFallback.cs";

    AdapterRunSnapshot _snapshot = null!;
    GenerationReport _report = null!;

    void Establish() => _snapshot = Snapshot(
        Completed(Adapter, WithLocatedFallback(Write, WriteFallback)),
        Completed(OtherAdapter, WithLocatedFallback(Read, ViewFallback)));

    void Because()
    {
        var result = Generator.GenerateReport(_snapshot, Options, new());
        _report = result.Report ?? throw new InvalidOperationException(string.Join("; ", result.Refusals.Select(refusal => $"{refusal.Code}: {refusal.Message}")));
    }

    [Fact]
    void should_list_every_direct_and_derived_fact_once()
    {
        var rule = _report.Rules.Single(rule => rule.Id == NormalizationRule);
        var expected = _snapshot.Facts.Select(record => record.Fact.Id.Value).Concat(rule.Outputs);
        _report.Facts.Select(fact => fact.Id).Order(StringComparer.Ordinal).ShouldEqual(expected.Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData(WriteFallback)]
    [InlineData(ViewFallback)]
    void should_list_the_fallback_source_once_per_normalized_placement(string path) => _report.Facts
        .Where(fact => fact.Producer.Rule?.Id == NormalizationRule)
        .Select(fact => fact.LineageEvidence.Count(evidence => evidence.Source?.File?.Path == path)).ShouldEqual([1, 1]);

    static GenerationFact[] WithLocatedFallback(GenerationFact[] facts, string path) =>
    [
        .. facts.Select(fact => fact is ArtifactPlacementFact { MixedSliceFallback: { } fallback } placement
            ? placement with
            {
                MixedSliceFallback = fallback with
                {
                    Evidence = fallback.Evidence with
                    {
                        Source = Range(path, 1) with { FileIdentity = new() { Project = "Banking", Path = path } }
                    }
                }
            }
            : fact)
    ];
}
