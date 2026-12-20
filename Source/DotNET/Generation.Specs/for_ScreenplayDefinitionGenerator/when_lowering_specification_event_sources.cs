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
            .. BankingArtifacts(),
            .. Scenario(
                "E01",
                _command,
                [
                    new(SpecificationStepPhase.Given, SpecificationStepKind.Event, _event, Values: [new("name", SpecificationValueKind.Text, "Alice")], EventSource: Source(SpecificationValueKind.Text, "acct-1")),
                    new(SpecificationStepPhase.When, SpecificationStepKind.Command, _command, Values: [new("name", SpecificationValueKind.Text, "Bob")], EventSource: Source(SpecificationValueKind.Number, "42")),
                    new(SpecificationStepPhase.Then, SpecificationStepKind.Event, _event, Values: [new("name", SpecificationValueKind.Text, "Bob")], EventSource: Source(SpecificationValueKind.Boolean, "true"))
                ])
        ];

        _result = Generator.Generate(Snapshot(Completed(Adapter, [.. facts])), new ScreenplayGenerationOptions { Domain = "Banking" });
    }

    [Fact] void should_succeed() => _result.IsSuccess.ShouldBeTrue();
    [Fact] void should_lower_the_given_event_source() => _result.Source.ShouldContain("for \"acct-1\"");
    [Fact] void should_lower_the_when_command_source() => _result.Source.ShouldContain("for 42");
    [Fact] void should_lower_the_then_event_source() => _result.Source.ShouldContain("for true");

    static SpecificationEventSource Source(SpecificationValueKind kind, string scalar) => new() { Kind = kind, Scalar = scalar };
}
