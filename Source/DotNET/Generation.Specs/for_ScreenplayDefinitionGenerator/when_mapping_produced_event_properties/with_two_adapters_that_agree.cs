// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator.when_mapping_produced_event_properties;

public class with_two_adapters_that_agree : given.a_production_to_map
{
    GeneratedScreenplayDefinition _result;
    GeneratedScreenplayDefinition _reversed;

    void Because()
    {
        var first = MappingsFrom("first", null, Map("name", "name"), Map("owner", "owner"));
        var second = MappingsFrom("second", null, Map("owner", "owner"), Map("name", "name"));
        _result = GenerateFromTwoAdapters(Registration(), first, second);
        _reversed = GenerateFromTwoAdapters(Registration(), first, second, reversed: true);
    }

    [Fact] void should_write_each_mapping_once() => _result.Source.Split("owner = owner").Length.ShouldEqual(2);
    [Fact] void should_report_nothing() => Describe(_result.Diagnostics).ShouldEqual(string.Empty);
    [Fact] void should_be_independent_of_contribution_order() => _reversed.Source.ShouldEqual(_result.Source);
}
