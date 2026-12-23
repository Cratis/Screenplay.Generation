// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator.when_binding_a_specification_event_source_from_a_producer;

public class without_a_placement : given.a_specification_fixture
{
    GeneratedScreenplayDefinition _result = null!;

    void Because()
    {
        GenerationFact[] facts =
        [
            .. IdentifiedArtifacts().Where(fact => fact is not ArtifactPlacementFact placement || placement.Artifact != _command),
            .. SourcedEventScenario()
        ];
        _result = Generator.Generate(Snapshot(Completed(Adapter, facts)), new() { Domain = "Banking" });
    }

    [Fact] void should_omit_the_scenario() => _result.Source.ShouldNotContain("specification ScenarioReplay");
    [Fact] void should_report_the_unbound_source() => HasDiagnostic(GenerationDiagnosticCodes.UnsupportedSpecificationEventSource, SubjectOf("Specs.Replay")).ShouldBeTrue();
    [Fact] void should_report_the_unplaced_command() => HasDiagnostic(GenerationDiagnosticCodes.IncompleteArtifact, _command.Subject).ShouldBeTrue();
    [Fact] void should_mark_the_scenario_and_its_facts_as_omitted() => _result.AdapterRun!.Facts
        .Where(record => record.Fact is SpecificationScenarioFact or SpecificationStepFact or SpecificationValueFact)
        .Select(record => record.Disposition).ShouldEqual(Enumerable.Repeat(GenerationFactDisposition.OmittedWithDiagnostic, 5));

    bool HasDiagnostic(string code, SubjectId subject) => _result.Diagnostics.Any(diagnostic => diagnostic.Code == code && diagnostic.Subject == subject);
}
