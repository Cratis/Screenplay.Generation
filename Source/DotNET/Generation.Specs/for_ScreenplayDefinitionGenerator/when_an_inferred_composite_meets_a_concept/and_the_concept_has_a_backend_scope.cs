// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator.when_an_inferred_composite_meets_a_concept;

public class and_the_concept_has_a_backend_scope : given.a_composite_and_a_concept
{
    GeneratedScreenplayDefinition _result = null!;

    void Because()
    {
        var scope = new BackendScopeKey { Store = new() { Value = "dotnet://Ordering/Store" } };
        var concept = ConceptFacts().OfType<ArtifactDeclarationFact>().Single();
        var scopedConcept = concept with { Definition = concept.Definition with { Artifact = concept.Definition.Artifact with { Scope = scope } } };
        var store = new BackendScopeFact
        {
            Id = new() { Value = "concepts:store" }, Subject = scope.Store, Evidence = concept.Evidence,
            Definition = new() { Key = scope }
        };
        _result = Generate([.. Owner(), Composite()], [scopedConcept, store]);
    }

    [Fact] void should_keep_the_unscoped_composite() => CompositeNames(_result).ShouldEqual("Permissions");
    [Fact] void should_not_record_a_yield() => _result.AdapterRun!.Derivation!.Rules.Any(rule =>
        rule.Rule.Id == "cratis.screenplay.composite-concept-yield").ShouldBeFalse();
}
