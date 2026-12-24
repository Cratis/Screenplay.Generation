// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator.when_mapping_produced_event_properties;

public class with_an_imperative_production : given.a_production_to_map
{
    GeneratedScreenplayDefinition _result;
    GeneratedScreenplayDefinition _without;

    void Because()
    {
        GenerationFact[] facts = [.. Registration(), Relation(RelationshipKind.Handles, "RegisterHandler", Command), Imperative()];
        _without = Generate(facts);
        _result = Generate([.. facts, Mappings(Map("name", "name"))]);
    }

    [Fact] void should_keep_the_document_unchanged() => _result.Source.ShouldEqual(_without.Source);
    [Fact] void should_not_write_a_production() => _result.Source.ShouldNotContain("produces");
    [Fact] void should_omit_the_mapping_fact() => MappingRecord(_result).Disposition.ShouldEqual(GenerationFactDisposition.OmittedWithDiagnostic);

    RelationshipFact Imperative()
    {
        var production = (RelationshipFact)Relation(RelationshipKind.Produces, Command, Event);
        return production with
        {
            Id = new() { Value = "relationship:imperative" },
            Definition = production.Definition with { SourceMember = "Handle", Key = production.Definition.Key with { Discriminator = "imperative" } }
        };
    }
}
