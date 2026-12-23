// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator;

public class when_a_specification_has_an_unplaced_when_command : given.a_specification_fixture
{
    GeneratedScreenplayDefinition _result = null!;

    void Because() => _result = Generator.Generate(
        [new()
        {
            Adapter = Adapter,
            Facts =
            [
                .. IdentifiedArtifacts().Where(fact => fact is not ArtifactPlacementFact placement || placement.Artifact != _command),
                .. Scenario(
                    "Replay",
                    _event,
                    [
                        new(SpecificationStepPhase.When, SpecificationStepKind.Command, _command, Values: CommandValues(SpecificationValueKind.Text, "acct-1"), EventSource: new() { Kind = SpecificationValueKind.Text, Scalar = "acct-1" }),
                        new(SpecificationStepPhase.Then, SpecificationStepKind.Event, _event, Values: EventValues())
                    ])
            ]
        }],
        new() { Domain = "Banking" });

    [Fact] void should_omit_the_scenario() => _result.Source.ShouldNotContain("specification ScenarioReplay");
    [Fact] void should_report_the_unbound_source() => _result.Diagnostics.Any(diagnostic =>
        diagnostic.Code == GenerationDiagnosticCodes.UnsupportedSpecificationEventSource && diagnostic.Subject == SubjectOf("Specs.Replay")).ShouldBeTrue();
}
