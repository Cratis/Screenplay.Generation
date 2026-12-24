// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator.when_mapping_produced_event_properties;

public class with_no_mapping_fact : given.a_production_to_map
{
    GeneratedScreenplayDefinition _result;

    void Because() => _result = Generate(Registration());

    [Fact] void should_write_the_production_without_mappings() => _result.Source.ShouldContain("produces ProjectRegistered");
    [Fact] void should_not_write_a_mapping() => _result.Source.ShouldNotContain("name = name");
    [Fact] void should_report_nothing() => Describe(_result.Diagnostics).ShouldEqual(string.Empty);
}
