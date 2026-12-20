// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator;

public class when_lowering_specification_event_sources : given.a_specification_fixture
{
    GeneratedScreenplayDefinition _result = null!;

    void Because()
    {
        List<GenerationFact> facts =
        [
            .. IdentifiedArtifacts(),
            .. Scenario(
                "E01",
                _command,
                [
                    new(SpecificationStepPhase.Given, SpecificationStepKind.Event, _event, Values: EventValues(), EventSource: Source(SpecificationValueKind.Text, "acct-1")),
                    new(SpecificationStepPhase.When, SpecificationStepKind.Command, _command, Values: CommandValues(SpecificationValueKind.Text, "acct-2"), EventSource: Source(SpecificationValueKind.Text, "acct-2")),
                    new(SpecificationStepPhase.Then, SpecificationStepKind.Event, _event, Values: EventValues(), EventSource: Source(SpecificationValueKind.Text, "acct-3"))
                ])
        ];

        _result = Generator.Generate(Snapshot(Completed(Adapter, [.. facts])), new ScreenplayGenerationOptions { Domain = "Banking" });
    }

    [Fact] void should_succeed() => _result.IsSuccess.ShouldBeTrue();
    [Fact] void should_emit_the_scenario() => _result.Source.ShouldContain("specification ScenarioE01");
    [Fact] void should_lower_the_given_event_source() => _result.Source.ShouldContain("for \"acct-1\"");
    [Fact] void should_lower_the_when_command_source() => _result.Source.ShouldContain("for \"acct-2\"");
    [Fact] void should_lower_the_then_event_source() => _result.Source.ShouldContain("for \"acct-3\"");
    [Fact] void should_have_no_semantic_errors_in_the_scenario() => SpecificationErrors(_result.Source).ShouldEqual(0);

    static SpecificationEventSource Source(SpecificationValueKind kind, string scalar) => new() { Kind = kind, Scalar = scalar };
}
