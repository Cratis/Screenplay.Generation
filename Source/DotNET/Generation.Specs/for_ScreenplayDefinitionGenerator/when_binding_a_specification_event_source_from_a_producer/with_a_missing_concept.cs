// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator.when_binding_a_specification_event_source_from_a_producer;

public class with_a_missing_concept : given.a_specification_fixture
{
    GeneratedScreenplayDefinition _result = null!;

    void Because()
    {
        var missingConcept = Property("amount", "Amount", SubjectOf("Amount"));
        var artifacts = Tweak<ArtifactFact>(IdentifiedArtifacts(), fact => fact with
        {
            Definition = fact.Definition with { Properties = [.. fact.Definition.Properties, missingConcept] }
        });
        _result = Generator.Generate(
            [new() { Adapter = Adapter, Facts = [.. artifacts, .. SourcedEventScenario()] }],
            new() { Domain = "Banking" });
    }

    [Fact] void should_omit_the_scenario() => _result.Source.ShouldNotContain("specification ScenarioReplay");
    [Fact] void should_report_the_unbound_source() => _result.Diagnostics.Any(diagnostic =>
        diagnostic.Code == GenerationDiagnosticCodes.UnsupportedSpecificationEventSource && diagnostic.Subject == SubjectOf("Specs.Replay")).ShouldBeTrue();
    [Fact] void should_report_the_missing_concept() => _result.Diagnostics.Any(diagnostic =>
        diagnostic.Code == GenerationDiagnosticCodes.MissingConceptReference && diagnostic.Subject == SubjectOf("Amount")).ShouldBeTrue();
}
