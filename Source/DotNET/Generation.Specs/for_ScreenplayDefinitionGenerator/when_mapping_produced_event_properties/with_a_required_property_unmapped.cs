// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator.when_mapping_produced_event_properties;

public class with_a_required_property_unmapped : given.a_production_to_map
{
    GeneratedScreenplayDefinition _result;

    void Because() => _result = Generate([.. Registration(), Mappings(Map("name", "name"))]);

    [Fact] void should_keep_the_proven_mapping() => _result.Source.ShouldContain("name = name");
    [Fact] void should_report_the_command_event_and_property() => Describe(_result.Diagnostics).ShouldEqual($"GEN0109 | Warning | Unknown | {SubjectOf(Command).Value} | Accounts/Registration/RegisterProject.cs:7:1-7:20 | Command 'RegisterProject' produces 'ProjectRegistered' without a mapping for required property 'owner'");
    [Fact] void should_still_succeed() => _result.IsSuccess.ShouldBeTrue();
    [Fact] void should_lower_the_mapping_fact() => MappingRecord(_result).Disposition.ShouldEqual(GenerationFactDisposition.Lowered);
    [Fact] void should_link_the_diagnostic_to_the_mapping_fact() => MappingRecord(_result).Diagnostics.Select(_ => _.Code).ShouldContainOnly("GEN0109");
}
