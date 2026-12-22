// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_GenerationReport;

public class when_production_is_imperative : given.a_report_fixture
{
    GenerationReportResult _result = null!;
    GenerationFact _production = null!;

    AdapterRunSnapshot _snapshot = null!;

    void Establish()
    {
        _production = Relation(RelationshipKind.Produces, "Register", "Registered", "imperative");
        _snapshot = WithFacts(
        [
            .. Artifact(ArtifactKind.Command, "Register", "Register", GenerationSliceKind.StateChange, 1, "Register.cs"),
            .. Artifact(ArtifactKind.Event, "Registered", "Register", GenerationSliceKind.StateChange, 2),
            _production
        ]);
    }

    void Because() => _result = Report(_snapshot);

    [Fact] void should_represent_the_production() => _result.Report!.Facts.Single(fact => fact.Id == _production.Id.Value).Disposition.ShouldEqual(GenerationReportDisposition.Represented);
    [Fact] void should_not_link_the_production() => Links(_result)[_production.Id.Value].ShouldBeNull();
}
