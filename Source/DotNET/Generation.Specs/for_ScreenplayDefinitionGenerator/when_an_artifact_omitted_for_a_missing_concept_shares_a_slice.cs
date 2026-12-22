// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator;

public class when_an_artifact_omitted_for_a_missing_concept_shares_a_slice : given.mixed_slice_generation
{
    GeneratedScreenplayDefinition _shared = null!;
    GeneratedScreenplayDefinition _sharedReversed = null!;
    GeneratedScreenplayDefinition _fallback = null!;
    GeneratedScreenplayDefinition _fallbackReversed = null!;

    void Because()
    {
        var amount = Artifact(ArtifactKind.Concept, "Amount", "Shared", GenerationSliceKind.StateView, 3).OfType<ArtifactFact>().Single();
        var shared = Artifact(ArtifactKind.ReadModel, "View", "Shared", GenerationSliceKind.StateView, 2, properties: [Property("total", "Amount", amount.Subject)])
            .Select(fact => fact with { Evidence = fact.Evidence with { Adapter = OtherAdapter } }).ToArray();
        var fallback = Artifact(ArtifactKind.ReadModel, "OmittedView", "Write", GenerationSliceKind.StateView, 4, properties: [Property("total", "Amount", amount.Subject)]);

        _shared = GenerateRun([.. Write, amount], shared);
        _sharedReversed = GenerateRun([.. Write, amount], shared, reverse: true);
        _fallback = GenerateRun([.. Write, amount, .. fallback], Read);
        _fallbackReversed = GenerateRun([.. Write, amount, .. fallback], Read, reverse: true);
    }

    [Fact] void should_generate_successfully() => _shared.IsSuccess.ShouldBeTrue();
    [Fact] void should_keep_the_original_slice_name() => _shared.Source.ShouldContain("slice StateChange Shared");
    [Fact] void should_not_report_a_split() => _shared.Diagnostics.Any(diagnostic => diagnostic.Code == GenerationDiagnosticCodes.MixedSliceKindsSplit).ShouldBeFalse();
    [Fact] void should_not_record_any_placement_changes() => _shared.Graph.PlacementNormalizations.ShouldBeEmpty();
    [Fact] void should_report_the_missing_concept_reference_once() => _shared.Diagnostics.Count(diagnostic => diagnostic.Code == GenerationDiagnosticCodes.MissingConceptReference).ShouldEqual(1);
    [Fact] void should_keep_the_fallback_slice_name() => _fallback.Source.ShouldContain("slice StateChange Write");
    [Fact] void should_not_append_a_kind_suffix() => _fallback.Source.ShouldNotContain("slice StateChange WriteStateChange");
    [Fact] void should_keep_the_original_slice_source_regardless_of_adapter_order() => _sharedReversed.Source.ShouldEqual(_shared.Source);
    [Fact] void should_keep_the_fallback_slice_source_regardless_of_adapter_order() => _fallbackReversed.Source.ShouldEqual(_fallback.Source);
}
