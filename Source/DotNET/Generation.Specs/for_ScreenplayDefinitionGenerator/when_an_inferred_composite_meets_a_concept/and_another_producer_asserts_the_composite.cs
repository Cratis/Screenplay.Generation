// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator.when_an_inferred_composite_meets_a_concept;

public class and_another_producer_asserts_the_composite : given.a_composite_and_a_concept
{
    GeneratedScreenplayDefinition[] _results = null!;

    void Because()
    {
        var composite = Composite();
        var asserted = composite with
        {
            Id = new() { Value = "concepts:asserted-permissions" },
            Evidence = composite.Evidence with { Adapter = Other },
            YieldsToConcept = false
        };
        var (foreignMember, foreignUse) = Field(asserted, "bits", "Int");
        _results =
        [
            Generate([.. Owner(), composite], [.. ConceptFacts(), asserted]),
            Generate([.. Owner(), composite], [.. ConceptFacts(), foreignMember, foreignUse])
        ];
    }

    [Fact] void should_keep_the_composite_in_both_cases() => _results.SelectMany(CompositeNames).ShouldEqual("Permissions", "Permissions");
    [Fact] void should_keep_the_conflict_in_both_cases() => _results.All(result => result.Diagnostics.Any(diagnostic =>
        diagnostic.Code == GenerationDiagnosticCodes.ConflictingTypeUseTarget)).ShouldBeTrue();
}
