// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator;

public class when_specification_event_sources_are_decimals : given.a_specification_fixture
{
    GeneratedScreenplayDefinition _result = null!;

    void Because() => _result = Generator.Generate(
        Snapshot(Completed(Adapter, [.. IdentifiedArtifacts("Decimal"), .. Scenario(
            "D01",
            _command,
            [Command("1.00000000000000000000000000001"), Event()]), .. Scenario(
            "D02",
            _command,
            [Command("1.50"), Event()])])),
        new ScreenplayGenerationOptions { Domain = "Banking" });

    [Fact] void should_reject_a_number_that_rounds() => _result.Diagnostics
        .Where(_ => _.Code == GenerationDiagnosticCodes.UnsupportedSpecificationEventSource)
        .Select(_ => _.Subject!.Value).ShouldContainOnly("dotnet://Banking/Specs.D01");

    [Fact] void should_not_emit_the_rounded_scenario() => _result.Source.ShouldNotContain("ScenarioD01");
    [Fact] void should_lower_the_canonical_literal_of_the_exact_number() => _result.Source.ShouldContain("for 1.5");

    StepSpec Command(string scalar) =>
        new(SpecificationStepPhase.When, SpecificationStepKind.Command, _command, Values: CommandValues(SpecificationValueKind.Number, scalar), EventSource: new() { Kind = SpecificationValueKind.Number, Scalar = scalar });

    StepSpec Event() => new(SpecificationStepPhase.Then, SpecificationStepKind.Event, _event, Values: EventValues());
}
