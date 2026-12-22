// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator;

public class when_an_omitted_artifact_would_move_an_event_into_a_collision : given.mixed_slice_generation
{
    static readonly BackendScopeKey _store = new() { Store = new() { Value = "dotnet://Banking/ReportingStore" } };

    GeneratedScreenplayDefinition _result = null!;
    GeneratedScreenplayDefinition _reversed = null!;

    void Because()
    {
        var amount = Artifact(ArtifactKind.Concept, "Amount", "Shared", GenerationSliceKind.StateView, 1).OfType<ArtifactFact>().Single();
        var store = new BackendScopeFact { Id = new() { Value = "reporting-store" }, Subject = _store.Store, Evidence = amount.Evidence, Definition = new() { Key = _store } };
        var shared = Artifact(ArtifactKind.Event, "ScopedEvent", "Shared", GenerationSliceKind.StateChange, 2).Select(fact => fact switch
        {
            ArtifactFact artifact => artifact with { Definition = artifact.Definition with { Name = "E", Key = artifact.Definition.Key with { Scope = _store } } },
            ArtifactPlacementFact placement => placement with
            {
                Artifact = placement.Artifact with { Scope = _store },
                MixedSliceFallback = new() { Slice = "Target", Evidence = placement.Evidence }
            },
            _ => fact
        });
        var target = Artifact(ArtifactKind.Event, "UnscopedEvent", "Target", GenerationSliceKind.StateChange, 3)
            .Select(fact => fact is ArtifactFact artifact ? artifact with { Definition = artifact.Definition with { Name = "E" } } : fact);
        var view = Artifact(ArtifactKind.ReadModel, "View", "Shared", GenerationSliceKind.StateView, 4, properties: [Property("total", "Amount", amount.Subject)])
            .Select(fact => fact with { Evidence = fact.Evidence with { Adapter = OtherAdapter } }).ToArray();
        GenerationFact[] events = [amount, store, .. shared, .. target];

        _result = GenerateRun(events, view);
        _reversed = GenerateRun(events, view, reverse: true);
    }

    [Theory]
    [InlineData(GenerationDiagnosticCodes.BackendScopeOutputCollision)]
    [InlineData(GenerationDiagnosticCodes.ConflictingMixedSliceSplit)]
    [InlineData(GenerationDiagnosticCodes.ConflictingSliceKind)]
    [InlineData(GenerationDiagnosticCodes.MixedSliceKindsSplit)]
    void should_not_report_a_collision(string code) => _result.Diagnostics.Any(diagnostic => diagnostic.Code == code).ShouldBeFalse();

    [Fact] void should_generate_successfully() => _result.IsSuccess.ShouldBeTrue();
    [Fact] void should_keep_the_scoped_event_in_its_original_slice() => _result.Source.ShouldContain("slice StateChange Shared");
    [Fact] void should_keep_the_other_event_in_the_target_slice() => _result.Source.ShouldContain("slice StateChange Target");
    [Fact] void should_keep_source_regardless_of_adapter_order() => _reversed.Source.ShouldEqual(_result.Source);
}
