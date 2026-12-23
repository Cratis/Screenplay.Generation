// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_GenerationReport;

public class when_a_role_states_a_read_model_key : given.a_report_fixture
{
    GenerationReportResult _result = null!;

    void Because()
    {
        var subject = SubjectOf("BatchCard");
        _result = Report(WithFacts(
        [
            .. Artifact(ArtifactKind.ReadModel, "BatchCard", "View", GenerationSliceKind.StateView, 1, properties: [Property("id", "Uuid")]),
            new ArtifactMemberRoleFact
            {
                Id = new() { Value = "role:batch-card-id" },
                Subject = subject,
                Evidence = EvidenceAt("BatchCard.cs", 1),
                Definition = new()
                {
                    Member = new() { Artifact = new() { Subject = subject, Kind = ArtifactKind.ReadModel }, Name = "id" },
                    Role = ArtifactMemberRoleKind.Identifier
                }
            }
        ]));
    }

    [Fact]
    void should_report_the_key_as_an_identifying_property() => Meaning(_result).EnumerateArray().Single()
        .GetProperty("definition").GetProperty("properties").EnumerateArray().Single().GetProperty("identifier").GetBoolean().ShouldBeTrue();

    [Fact]
    void should_link_the_role_to_the_read_model_it_identifies() => Links(_result)["role:batch-card-id"].ShouldEqual("readModel:Accounts.Opening.View.BatchCard");
}
