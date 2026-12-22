// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_GenerationReport;

public class when_evidence_changes_represented_placement : given.a_report_fixture
{
    GenerationReportResult _original = null!;
    GenerationReportResult _changed = null!;

    void Because()
    {
        var facts = Event("Registered", "Register");
        var placement = (ArtifactPlacementFact)facts[1];
        var original = new ArtifactSourcePlacementCandidateFact
        {
            Id = new() { Value = "candidate:original" }, Subject = placement.Subject, Evidence = placement.Evidence,
            Definition = new() { Artifact = placement.Artifact, Owner = placement.Artifact, Policy = new(), Reason = ArtifactSourcePlacementReason.Self, SliceKind = GenerationSliceKind.StateChange }
        };
        var alternate = original with
        {
            Id = new() { Value = "candidate:alternate" }, Evidence = original.Evidence with { Strength = EvidenceStrength.Configured },
            Definition = original.Definition with { SliceKind = GenerationSliceKind.Translate }
        };
        var options = Options with { SourcePlacementResolver = new PlacementResolver(placement.Placement) };
        _original = Generator.GenerateReport(WithFacts(facts[0], original, alternate), options, new());
        _changed = Generator.GenerateReport(WithFacts(facts[0], original with { Evidence = original.Evidence with { Strength = EvidenceStrength.Conventional } }, alternate), options, new());
    }

    [Fact] void should_change_the_meaning() => (Meaning(_original).GetRawText() != Meaning(_changed).GetRawText()).ShouldBeTrue();
    [Fact] void should_change_the_semantic_fingerprint() => (Semantic(_original) != Semantic(_changed)).ShouldBeTrue();

    sealed class PlacementResolver(ArtifactPlacement placement) : IArtifactSourcePlacementResolver
    {
        public SourcePlacementResolutionResult Resolve(SourcePlacementResolutionRequest request) => new()
        {
            Artifact = request.Artifact,
            Placement = placement with { SliceKind = request.SliceKind }
        };
    }
}
