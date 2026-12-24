// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator.when_mapping_produced_event_properties;

public class with_unusable_mappings : given.a_production_to_map
{
    GeneratedScreenplayDefinition _result;

    void Because() => _result = Generate(
    [
        .. Registration(
            [Property("name"), Property("count", "Int"), Property("alias", isOptional: true)],
            [Property("name"), Property("owner"), Property("size"), Property("title"), Property("count")]),
        Mappings(Map("name", "name"), Map("owner", "missing"), Map("size", "name"), Map("count", "count"), Map("title", "alias"), Map("unknown", "count"))
    ]);

    [Fact] void should_report_every_unusable_mapping() => _result.Diagnostics.Where(_ => _.Code == "GEN0110").Select(_ => _.Message).ShouldContainOnly(
        "Command 'RegisterProject' produces 'ProjectRegistered' with an unusable mapping for property 'count': the type of command property 'count' does not fit",
        "Command 'RegisterProject' produces 'ProjectRegistered' with an unusable mapping for property 'owner': the command has no property 'missing'",
        "Command 'RegisterProject' produces 'ProjectRegistered' with an unusable mapping for property 'title': the type of command property 'alias' does not fit",
        "Command 'RegisterProject' produces 'ProjectRegistered' with an unusable mapping for property 'unknown': the event has no such property");

    [Fact] void should_report_the_required_targets_as_missing() => _result.Diagnostics.Count(_ => _.Code == "GEN0109").ShouldEqual(3);
    [Fact] void should_keep_the_usable_mappings() => _result.Source.ShouldContain("size = name");
    [Fact] void should_leave_out_the_unusable_mappings() => _result.Source.ShouldNotContain("owner = ");
    [Fact] void should_partially_lower_the_mapping_fact() => MappingRecord(_result).Disposition.ShouldEqual(GenerationFactDisposition.PartiallyLowered);
}
