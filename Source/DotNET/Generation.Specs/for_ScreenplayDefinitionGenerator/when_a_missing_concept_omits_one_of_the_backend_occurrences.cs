// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator;

public class when_a_missing_concept_omits_one_of_the_backend_occurrences : given.mixed_slice_generation
{
    static readonly BackendScopeKey _store = new() { Store = new() { Value = "dotnet://Banking/ReportingStore" } };

    [Theory]
    [InlineData(true, "StoreView")]
    [InlineData(false, "StoreView")]
    [InlineData(true, null)]
    void should_write_the_view_that_has_no_missing_concept(bool scopedWrite, string? fallback)
    {
        var forward = GenerateOccurrences(scopedWrite, fallback, anotherView: false);
        var reversed = GenerateOccurrences(scopedWrite, fallback, anotherView: false, reverse: true);

        SubjectsWith(forward, GenerationDiagnosticCodes.BackendScopeOutputCollision).ShouldBeEmpty();
        SubjectsWith(forward, GenerationDiagnosticCodes.MissingConceptReference).ShouldEqual([SubjectOf("Amount")]);
        forward.Source.ShouldNotContain("total Amount");
        forward.IsSuccess.ShouldBeTrue();
        forward.Source.ShouldContain("readmodel View");
        reversed.Source.ShouldEqual(forward.Source);
        Describe(reversed.Diagnostics).ShouldEqual(Describe(forward.Diagnostics));
    }

    [Fact]
    void should_report_only_the_written_occurrences_as_colliding()
    {
        var forward = GenerateOccurrences(scopedWrite: true, fallback: null, anotherView: true);
        var reversed = GenerateOccurrences(scopedWrite: true, fallback: null, anotherView: true, reverse: true);

        forward.IsSuccess.ShouldBeFalse();
        SubjectsWith(forward, GenerationDiagnosticCodes.BackendScopeOutputCollision).ShouldContainOnly([SubjectOf("OtherView"), SubjectOf("View")]);
        SubjectsWith(forward, GenerationDiagnosticCodes.MissingConceptReference).ShouldEqual([SubjectOf("Amount")]);
        forward.Source.ShouldNotContain("readmodel View");
        reversed.Source.ShouldEqual(forward.Source);
        Describe(reversed.Diagnostics).ShouldEqual(Describe(forward.Diagnostics));
    }

    GeneratedScreenplayDefinition GenerateOccurrences(bool scopedWrite, string? fallback, bool anotherView, bool reverse = false)
    {
        var amount = Artifact(ArtifactKind.Concept, "Amount", "Shared", GenerationSliceKind.StateView, 3).OfType<ArtifactFact>().Single();
        var store = new BackendScopeFact { Id = new() { Value = "reporting-store" }, Subject = _store.Store, Evidence = amount.Evidence, Definition = new() { Key = _store } };
        var write = scopedWrite ? Write.Select(fact => InStore(fact)) : Write;
        var omitted = Artifact(ArtifactKind.ReadModel, "StoreView", "Shared", GenerationSliceKind.StateView, 4, properties: [Property("total", "Amount", amount.Subject)])
            .Select(fact => InStore(fact, "View", fallback));
        var other = anotherView
            ? Artifact(ArtifactKind.ReadModel, "OtherView", "Shared", GenerationSliceKind.StateView, 5).Select(fact => InStore(fact, "View"))
            : [];
        var read = Read.Select(fact => fact is ArtifactPlacementFact placement ? placement with { MixedSliceFallback = null } : fact);
        return GenerateRun([.. write, amount, store, .. omitted, .. other], [.. read], reverse);
    }

    static GenerationFact InStore(GenerationFact fact, string? name = null, string? fallback = null) => fact switch
    {
        ArtifactFact artifact => artifact with
        {
            Definition = artifact.Definition with { Name = name ?? artifact.Definition.Name, Key = artifact.Definition.Key with { Scope = _store } }
        },
        ArtifactPlacementFact placement => placement with
        {
            Artifact = placement.Artifact with { Scope = _store },
            MixedSliceFallback = fallback is null ? placement.MixedSliceFallback : new() { Slice = fallback, Evidence = placement.Evidence }
        },
        _ => fact
    };

    static IEnumerable<SubjectId?> SubjectsWith(GeneratedScreenplayDefinition result, string code) =>
        result.Diagnostics.Where(diagnostic => diagnostic.Code == code).Select(diagnostic => diagnostic.Subject);
}
