// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator;

public class when_lowering_numeric_specification_event_sources : given.a_specification_fixture
{
    GeneratedScreenplayDefinition _result = null!;

    void Because() => _result = Generator.Generate(
        Snapshot(Completed(Adapter, [.. IdentifiedArtifacts("Int"), .. Scenario(
            "N01",
            _command,
            [
                new(SpecificationStepPhase.When, SpecificationStepKind.Command, _command, Values: CommandValues(SpecificationValueKind.Number, "42"), EventSource: new() { Kind = SpecificationValueKind.Number, Scalar = "42.0" }),
                new(SpecificationStepPhase.Then, SpecificationStepKind.Event, _event, Values: EventValues(), EventSource: new() { Kind = SpecificationValueKind.Number, Scalar = "42" })
            ]), .. Scenario(
            "N02",
            _command,
            [
                new(SpecificationStepPhase.When, SpecificationStepKind.Command, _command, Values: CommandValues(SpecificationValueKind.Number, "2147483648"), EventSource: new() { Kind = SpecificationValueKind.Number, Scalar = "2147483648" }),
                new(SpecificationStepPhase.Then, SpecificationStepKind.Event, _event, Values: EventValues())
            ])])),
        new ScreenplayGenerationOptions { Domain = "Banking" });

    [Fact] void should_emit_the_scenario() => _result.Source.ShouldContain("specification ScenarioN01");
    [Fact] void should_succeed() => _result.IsSuccess.ShouldBeTrue();
    [Fact] void should_lower_the_canonical_literal() => _result.Source.ShouldContain("for 42");
    [Fact] void should_not_cap_whole_numbers_at_the_int32_range() => _result.Source.ShouldContain("for 2147483648");
    [Fact] void should_not_keep_the_written_fraction() => _result.Source.ShouldNotContain("42.0");
    [Fact] void should_have_no_semantic_errors_in_the_scenario() => SpecificationErrors(_result.Source).ShouldEqual(0);
}
