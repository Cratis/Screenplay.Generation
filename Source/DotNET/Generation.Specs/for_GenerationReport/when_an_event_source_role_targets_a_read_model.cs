// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_GenerationReport;

public class when_an_event_source_role_targets_a_read_model : given.a_report_fixture
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    void should_retain_the_role_as_provenance_without_contributing_a_key(bool hasStatedKey)
    {
        var subject = SubjectOf("BatchCard");
        var id = Property("batchId", "Uuid") with { IsIdentifier = hasStatedKey };
        var role = new ArtifactMemberRoleFact
        {
            Id = new() { Value = "role:batch-card-event-source" },
            Subject = subject,
            Evidence = EvidenceAt("BatchCard.cs", 1),
            Definition = new()
            {
                Member = new() { Artifact = new() { Subject = subject, Kind = ArtifactKind.ReadModel }, Name = "batchId" },
                Role = ArtifactMemberRoleKind.EventSourceIdentifier
            }
        };

        var result = Report(WithFacts([.. Artifact(ArtifactKind.ReadModel, "BatchCard", "View", GenerationSliceKind.StateView, 1, properties: [id]), role]));

        var reportedRole = result.Report!.Facts.Single(fact => fact.Id == role.Id.Value);
        (result.Definition.Source.Contains("batchId Uuid key", StringComparison.Ordinal), reportedRole.Disposition, reportedRole.Meaning)
            .ShouldEqual((hasStatedKey, GenerationReportDisposition.ReportOnly, null));
    }
}
