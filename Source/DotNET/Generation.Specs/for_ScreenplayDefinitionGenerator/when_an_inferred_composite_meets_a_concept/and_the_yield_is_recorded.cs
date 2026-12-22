// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator.when_an_inferred_composite_meets_a_concept;

public class and_the_yield_is_recorded : given.a_composite_and_a_concept
{
    GeneratedScreenplayDefinition _result = null!;
    GenerationFact[] _withdrawn = null!;
    GenerationDerivationRuleRecord _rule = null!;
    FactId _conceptDeclaration = null!;

    void Because()
    {
        var composite = Composite();
        var (member, use) = Field(composite, "bits", "Int", Target);
        var policy = new TypeUseBindingPolicyFact
        {
            Id = new() { Value = "critter-stack:bits-policy" }, Subject = composite.Subject, Evidence = composite.Evidence,
            Definition = new() { TypeUse = use.Id, Policy = TypeUseBindingPolicyKind.ConceptOnlyWithUnboundFallback }
        };
        var ownerUse = Owner().OfType<ArtifactMemberTypeUseFact>().Single();
        var binding = new TypeUseBindingFact
        {
            Id = new() { Value = "critter-stack:closure-binding" }, Subject = ownerUse.Subject, Evidence = ownerUse.Evidence,
            Definition = new() { Member = ownerUse.Definition.Member, Target = composite.Definition.Key }
        };
        var concepts = ConceptFacts();
        _conceptDeclaration = concepts.OfType<ArtifactDeclarationFact>().Single().Id;
        _withdrawn = [composite, member, use, policy, binding];
        _result = Generate([.. Owner(), .. _withdrawn], concepts);
        _rule = _result.AdapterRun!.Derivation!.Rules.Single(rule => rule.Rule.Id == "cratis.screenplay.composite-concept-yield");
    }

    [Fact] void should_retain_withdrawn_facts_and_their_evidence_as_provenance() => _result.AdapterRun!.Facts
        .Where(record => record.Disposition == GenerationFactDisposition.ProvenanceOnly && _withdrawn.Any(fact => fact.Id == record.Fact.Id))
        .Select(record => AdapterRunProjection(record.Fact)).Order(StringComparer.Ordinal)
        .ShouldEqual(_withdrawn.Select(AdapterRunProjection).Order(StringComparer.Ordinal));
    [Fact] void should_record_the_withdrawn_facts_and_the_concept_declaration() => _rule.Inputs.Select(id => id.Value).Order(StringComparer.Ordinal)
        .ShouldEqual(_withdrawn.Select(fact => fact.Id.Value).Append(_conceptDeclaration.Value).Order(StringComparer.Ordinal));
    [Fact] void should_version_the_rule() => _rule.Rule.Version.ShouldEqual("1.0.0");
    [Fact] void should_not_add_derived_facts() => _rule.Outputs.ShouldBeEmpty();
    [Fact] void should_not_add_a_diagnostic() => _rule.Diagnostics.ShouldBeEmpty();
}
