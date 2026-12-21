// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator;

public class when_an_imperative_production_suppresses_declared_productions : given.a_specification_fixture
{
    GeneratedScreenplayDefinition _result = null!;

    void Because() => _result = Generator.Generate(
        Snapshot(Completed(Adapter, [
            .. IdentifiedArtifacts(),
            .. Artifact(ArtifactKind.Event, "AccountClosed", "Register", GenerationSliceKind.StateChange, 5, properties: [new() { Name = "name", Type = new TypeReferenceDefinition { Name = "String" } }]),
            Relation(RelationshipKind.Produces, "RegisterAccount", "AccountClosed", "imperative"),
            .. Scenario("P01", _command, [
                new(SpecificationStepPhase.Then, SpecificationStepKind.Event, _event, Values: EventValues(), EventSource: new() { Kind = SpecificationValueKind.Text, Scalar = "acct-1" })])])),
        new ScreenplayGenerationOptions { Domain = "Banking" });

    [Fact] void should_not_count_the_suppressed_production() => _result.Diagnostics
        .Count(_ => _.Code == GenerationDiagnosticCodes.UnsupportedSpecificationEventSource).ShouldEqual(1);

    [Fact] void should_not_emit_the_scenario() => _result.Source.ShouldNotContain("ScenarioP01");
}
