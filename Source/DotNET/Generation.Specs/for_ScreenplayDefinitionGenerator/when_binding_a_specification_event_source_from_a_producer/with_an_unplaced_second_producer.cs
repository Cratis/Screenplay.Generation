// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator.when_binding_a_specification_event_source_from_a_producer;

public class with_an_unplaced_second_producer : given.a_specification_fixture
{
    [Theory]
    [InlineData("String", false)]
    [InlineData("Int", false)]
    [InlineData("String", true)]
    void should_still_emit_a_bindable_scenario(string identifierType, bool optional)
    {
        var unplaced = Artifact(ArtifactKind.Command, "Retry", "Register", GenerationSliceKind.StateChange, 5, properties:
            [new() { Name = "id", Type = new() { Name = identifierType, IsOptional = optional }, IsIdentifier = true }]).OfType<ArtifactFact>().Single();
        var result = Generator.Generate(
            [new()
            {
                Adapter = Adapter,
                Facts =
                [
                    .. IdentifiedArtifacts(),
                    unplaced,
                    Relation(RelationshipKind.Produces, "Retry", "AccountRegistered"),
                    .. SourcedEventScenario()
                ]
            }],
            new() { Domain = "Banking" });

        result.Source.ShouldContain("specification ScenarioReplay");
        SpecificationErrors(result.Source).ShouldEqual(0);
    }
}
