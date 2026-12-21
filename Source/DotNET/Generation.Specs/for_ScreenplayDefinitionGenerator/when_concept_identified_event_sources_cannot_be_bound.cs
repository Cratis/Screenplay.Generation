// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator;

public class when_concept_identified_event_sources_cannot_be_bound : given.a_specification_fixture
{
    const string AccountId = "3f2504e0-4f89-11d3-9a0c-0305e82c3301";
    GeneratedScreenplayDefinition[] _results = [];

    void Because()
    {
        var (unrepresented, unrepresentedFacts) = Concept("AccountId", GenerationPrimitiveKind.Uuid);
        var (date, dateFacts) = Concept("OpenedOn", GenerationPrimitiveKind.Date);
        var (uuid, uuidFacts) = Concept("AccountId", GenerationPrimitiveKind.Uuid);
        var (number, numberFacts) = Concept("AccountNumber", GenerationPrimitiveKind.WholeNumber);
        var status = SubjectOf("Concepts.AccountStatus");
        _results =
        [
            Generate("R01", [.. unrepresentedFacts.Where(_ => _ is not ConceptRepresentationFact)], Reference("AccountId", unrepresented), SpecificationValueKind.Text, AccountId),
            Generate("R02", dateFacts, Reference("OpenedOn", date), SpecificationValueKind.Text, "2024-01-01"),
            Generate("R03", EnumConcept(status), Reference("AccountStatus", status), SpecificationValueKind.Text, "open"),
            Generate("R04", uuidFacts, Reference("AccountId", uuid), SpecificationValueKind.Number, "7"),
            Generate("R05", numberFacts, Reference("AccountNumber", number), SpecificationValueKind.Text, "acct-1"),
            Generate("R06", uuidFacts, new TypeReferenceDefinition { Name = "AccountId" }, SpecificationValueKind.Text, AccountId)
        ];
    }

    [Fact] void should_refuse_every_source_with_a_located_diagnostic() => _results
        .Select(_ => _.Diagnostics.Single(diagnostic => diagnostic.Code == GenerationDiagnosticCodes.UnsupportedSpecificationEventSource))
        .All(_ => _.Source is not null && _.Severity == GenerationDiagnosticSeverity.Error)
        .ShouldBeTrue();

    [Fact] void should_attribute_each_refusal_to_its_scenario() => _results
        .Select(_ => _.Diagnostics.Single(diagnostic => diagnostic.Code == GenerationDiagnosticCodes.UnsupportedSpecificationEventSource).Subject!.Value)
        .ShouldEqual(
            SubjectOf("Specs.R01").Value,
            SubjectOf("Specs.R02").Value,
            SubjectOf("Specs.R03").Value,
            SubjectOf("Specs.R04").Value,
            SubjectOf("Specs.R05").Value,
            SubjectOf("Specs.R06").Value);

    [Fact] void should_omit_every_scenario() => _results.Any(_ => _.Source.Contains("specification Scenario", StringComparison.Ordinal)).ShouldBeFalse();

    static TypeReferenceDefinition Reference(string name, SubjectId subject) => new() { Name = name, Subject = subject };

    GenerationFact[] EnumConcept(SubjectId subject)
    {
        var evidence = EvidenceAt("Concepts/AccountStatus.cs", 1);
        return
        [
            new ArtifactFact
            {
                Id = new FactId { Value = "concept:AccountStatus" },
                Subject = subject,
                Definition = new ArtifactDefinition { Key = new ArtifactKey { Subject = subject, Kind = ArtifactKind.Concept }, Name = "AccountStatus" },
                Evidence = evidence
            },
            new ConceptRepresentationFact
            {
                Id = new FactId { Value = "concept-representation:AccountStatus" },
                Subject = subject,
                Definition = new ConceptRepresentationDefinition { Concept = subject, Kind = ConceptRepresentationKind.Enumeration, EnumerationValues = ["Open", "Closed"] },
                Evidence = evidence
            }
        ];
    }

    GeneratedScreenplayDefinition Generate(string id, GenerationFact[] concept, TypeReferenceDefinition identifier, SpecificationValueKind kind, string scalar) =>
        Generator.Generate(
            Snapshot(Completed(Adapter, [
                .. concept,
                .. IdentifiedArtifacts(identifier),
                .. Scenario(id, _command, [
                    new(SpecificationStepPhase.When, SpecificationStepKind.Command, _command, Values: CommandValues(kind, scalar), EventSource: new() { Kind = kind, Scalar = scalar }),
                    new(SpecificationStepPhase.Then, SpecificationStepKind.Event, _event, Values: EventValues())])])),
            new ScreenplayGenerationOptions { Domain = "Banking" });
}
