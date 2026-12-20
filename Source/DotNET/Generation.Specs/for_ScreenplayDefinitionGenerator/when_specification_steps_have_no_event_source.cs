// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator;

public class when_specification_steps_have_no_event_source : given.a_specification_fixture
{
    SpecificationStepDefinition _step = null!;

    void Establish()
    {
        var scenario = new SpecificationScenarioKey { Scenario = new SubjectId { Value = "dotnet://Banking/Specs.K01" } };
        _step = new SpecificationStepDefinition
        {
            Key = new SpecificationStepKey { Scenario = scenario, Index = 0 },
            Phase = SpecificationStepPhase.When,
            Kind = SpecificationStepKind.Command,
            Artifact = _command,
            Values = [new SpecificationValueKey { Step = new SpecificationStepKey { Scenario = scenario, Index = 0 }, Path = ["name"] }]
        };
    }

    [Fact] void should_keep_the_structural_key_bytes() => Structural.SpecificationStep(_step).ShouldEqual(
        "35:29:26:dotnet://Banking/Specs.K011:01:11:238:32:dotnet://Banking/RegisterAccount1:3-1:-1:55:1:149:35:29:26:dotnet://Banking/Specs.K011:09:1:14:name");
}
