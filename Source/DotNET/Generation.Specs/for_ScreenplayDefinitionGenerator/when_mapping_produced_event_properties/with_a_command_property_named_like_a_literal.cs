// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator.when_mapping_produced_event_properties;

public class with_a_command_property_named_like_a_literal : given.a_production_to_map
{
    GeneratedScreenplayDefinition[] _results = null!;

    void Because() => _results =
    [
        .. new[] { "true", "false", "null" }.Select(name => Generate([.. Registration([Property(name)], [Property("name")]), Mappings(Map("name", name))]))
    ];

    [Fact] void should_report_each_source_as_unusable() => _results.All(result => result.Diagnostics.Any(_ => _.Code == "GEN0110")).ShouldBeTrue();
    [Fact] void should_not_write_a_mapping() => _results.Any(result => result.Source.Contains("name = ", StringComparison.Ordinal)).ShouldBeFalse();
}
