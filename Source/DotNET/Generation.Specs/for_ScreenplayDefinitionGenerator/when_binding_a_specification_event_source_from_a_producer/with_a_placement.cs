// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator.when_binding_a_specification_event_source_from_a_producer;

public class with_a_placement : given.a_specification_fixture
{
    GeneratedScreenplayDefinition _result = null!;

    void Because() => _result = Generator.Generate(
        [new() { Adapter = Adapter, Facts = [.. IdentifiedArtifacts(), .. SourcedEventScenario()] }],
        new() { Domain = "Banking" });

    [Fact] void should_emit_the_scenario() => _result.Source.ShouldContain("specification ScenarioReplay");
    [Fact] void should_bind_the_source() => SpecificationErrors(_result.Source).ShouldEqual(0);
}
