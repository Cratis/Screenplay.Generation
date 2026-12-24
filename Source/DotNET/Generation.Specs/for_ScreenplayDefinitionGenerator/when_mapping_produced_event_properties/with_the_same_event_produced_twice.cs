// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator.when_mapping_produced_event_properties;

public class with_the_same_event_produced_twice : given.a_production_to_map
{
    GeneratedScreenplayDefinition _agreeing;
    GeneratedScreenplayDefinition _differing;
    GeneratedScreenplayDefinition _partlyStated;

    void Because()
    {
        GenerationFact[] facts = [.. Registration(), SecondProduction()];
        var name = Map("name", "name");
        var owner = Map("owner", "owner");
        _agreeing = Generate([.. facts, Mappings(name, owner), MappingsFrom("second", "other", name, owner)]);
        _differing = Generate([.. facts, Mappings(name, owner), MappingsFrom("second", "other", name, Map("owner", "name"))]);
        _partlyStated = Generate([.. facts, MappingsFrom("second", "other", name, owner)]);
    }

    [Fact] void should_write_one_production() => _agreeing.Source.Split("produces ProjectRegistered").Length.ShouldEqual(2);
    [Fact] void should_report_nothing_when_they_agree() => Describe(_agreeing.Diagnostics).ShouldEqual(string.Empty);
    [Fact] void should_keep_the_mappings_that_agree() => _differing.Source.ShouldContain("name = name");
    [Fact] void should_leave_out_the_mapping_that_differs() => _differing.Source.ShouldNotContain("owner = ");
    [Fact] void should_report_the_differing_property() => _differing.Diagnostics.Select(_ => _.Code).ShouldContainOnly("GEN0109", "GEN0110");
    [Fact] void should_use_the_stated_mappings_when_only_one_states_them() => _partlyStated.Source.ShouldContain("owner = owner");
    [Fact] void should_report_nothing_when_only_one_states_them() => Describe(_partlyStated.Diagnostics).ShouldEqual(string.Empty);

    RelationshipFact SecondProduction()
    {
        var production = (RelationshipFact)Relation(RelationshipKind.Produces, Command, Event, "other");
        return production with { Id = new() { Value = "relationship:second" } };
    }
}
