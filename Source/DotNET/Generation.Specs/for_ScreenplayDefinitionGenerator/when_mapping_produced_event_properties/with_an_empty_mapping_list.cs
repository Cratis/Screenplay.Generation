// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator.when_mapping_produced_event_properties;

public class with_an_empty_mapping_list : given.a_production_to_map
{
    GeneratedScreenplayDefinition _result;
    GeneratedScreenplayDefinition _onlyOptional;

    void Because()
    {
        _result = Generate([.. Registration(), Mappings()]);
        _onlyOptional = Generate([.. Registration(eventProperties: [Property("note", isOptional: true)]), Mappings()]);
    }

    [Fact] void should_keep_the_production() => _result.Source.ShouldContain("produces ProjectRegistered");
    [Fact] void should_report_each_required_property() => _result.Diagnostics.Select(_ => _.Code).ShouldContainOnly("GEN0109", "GEN0109");
    [Fact] void should_omit_the_mapping_fact() => MappingRecord(_result).Disposition.ShouldEqual(GenerationFactDisposition.OmittedWithDiagnostic);
    [Fact] void should_report_nothing_when_nothing_is_required() => Describe(_onlyOptional.Diagnostics).ShouldEqual(string.Empty);
    [Fact] void should_lower_the_fact_when_nothing_is_required() => MappingRecord(_onlyOptional).Disposition.ShouldEqual(GenerationFactDisposition.Lowered);
}
