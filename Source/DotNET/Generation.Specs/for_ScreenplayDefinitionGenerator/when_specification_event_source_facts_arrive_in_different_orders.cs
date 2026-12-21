// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator;

public class when_specification_event_source_facts_arrive_in_different_orders : given.a_specification_fixture
{
    GeneratedScreenplayDefinition _first = null!;
    GeneratedScreenplayDefinition _second = null!;

    void Because()
    {
        GenerationFact[] facts =
        [
            .. IdentifiedArtifacts(),
            .. Scenario(
                "E01",
                _command,
                [
                    new(SpecificationStepPhase.Given, SpecificationStepKind.Event, _event, EventSource: new() { Kind = SpecificationValueKind.Text, Scalar = "acct-1" }),
                    new(SpecificationStepPhase.When, SpecificationStepKind.Command, _command, EventSource: new() { Kind = SpecificationValueKind.Text, Scalar = "acct-2" }),
                    new(SpecificationStepPhase.Then, SpecificationStepKind.Event, _event, EventSource: new() { Kind = SpecificationValueKind.Text, Scalar = "acct-3" })
                ])
        ];
        var options = new ScreenplayGenerationOptions { Domain = "Banking" };

        _first = Generator.Generate(Snapshot(Completed(Adapter, facts)), options);
        _second = Generator.Generate(Snapshot(Completed(Adapter, [.. facts.Reverse()])), options);
    }

    [Fact] void should_succeed() => _first.IsSuccess.ShouldBeTrue();
    [Fact] void should_generate_identical_source() => _second.Source.ShouldEqual(_first.Source);
    [Fact] void should_lower_the_sources() => _first.Source.ShouldContain("for \"acct-1\"");
}
