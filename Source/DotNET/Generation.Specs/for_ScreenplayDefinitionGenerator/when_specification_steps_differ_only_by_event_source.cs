// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator;

public class when_specification_steps_differ_only_by_event_source : given.a_coverage_fixture
{
    GeneratedScreenplayDefinition _result = null!;

    void Because()
    {
        var scenario = Scenario(
            "S1",
            _command,
            [new(SpecificationStepPhase.When, SpecificationStepKind.Command, _command, Values: [new("name", SpecificationValueKind.Text, "Cratis")], EventSource: new() { Kind = SpecificationValueKind.Text, Scalar = "a" })]);
        var stepFact = scenario.OfType<SpecificationStepFact>().Single();

        _result = Run([
            .. BankingArtifacts(),
            .. scenario,
            stepFact with
            {
                Id = new FactId { Value = "spec:S1:step:other" },
                Definition = stepFact.Definition with { EventSource = new() { Kind = SpecificationValueKind.Text, Scalar = "b" } }
            }]);
    }

    [Fact] void should_report_a_step_conflict() => _result.Diagnostics.ShouldContain(_ => _.Code == GenerationDiagnosticCodes.ConflictingSpecificationStep);
    [Fact] void should_not_lower_either_source() => _result.Source.ShouldNotContain("for \"");
}
