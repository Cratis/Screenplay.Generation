// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_GenerationReport;

public class when_mapping_a_production : given.a_report_fixture
{
    GenerationReportResult _result = null!;
    AdapterRunSnapshot _snapshot = null!;
    ProductionMappingFact _mapping = null!;

    void Establish()
    {
        _mapping = new()
        {
            Id = new() { Value = "production-mapping:register" },
            Subject = SubjectOf("Register"),
            Evidence = EvidenceAt("Accounts/Register/Register.cs", 5),
            Definition = new()
            {
                Production = new() { Kind = RelationshipKind.Produces, Source = SubjectOf("Register"), Target = SubjectOf("Registered") },
                Mappings = [new() { EventProperty = "owner", SourceKind = EventPropertySourceKind.CommandProperty, SourceProperty = "owner" }]
            }
        };
        _snapshot = WithFacts(
        [
            .. Artifact(ArtifactKind.Command, "Register", "Register", GenerationSliceKind.StateChange, 1, "Register.cs", properties: [Property("owner", "String")]),
            .. Artifact(ArtifactKind.Event, "Registered", "Register", GenerationSliceKind.StateChange, 2, properties: [Property("owner", "String")]),
            Relation(RelationshipKind.Produces, "Register", "Registered"),
            _mapping
        ]);
    }

    void Because() => _result = Report(_snapshot);

    [Fact] void should_report_the_production_mapping_family() => Record().Family.ShouldEqual("productionMapping");
    [Fact] void should_represent_the_fact() => Record().Disposition.ShouldEqual(GenerationReportDisposition.Represented);
    [Fact] void should_link_the_fact_to_the_command() => Links(_result)[_mapping.Id.Value].ShouldEqual(Links(_result)["artifact:Register"]);

    GenerationReportFact Record() => _result.Report!.Facts.Single(fact => fact.Id == _mapping.Id.Value);
}
