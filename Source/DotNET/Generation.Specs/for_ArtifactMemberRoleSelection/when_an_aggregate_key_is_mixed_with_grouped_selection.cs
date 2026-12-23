// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ArtifactMemberRoleSelection;

public class when_an_aggregate_key_is_mixed_with_grouped_selection : for_ScreenplayDefinitionGenerator.given.a_lowering_fixture
{
    [Theory]
    [InlineData("alternateId")]
    [InlineData(null)]
    void should_report_the_conflict_and_not_apply_the_selection(string? member)
    {
        var subject = SubjectOf("BatchCard");
        var readModel = new ArtifactKey { Subject = subject, Kind = ArtifactKind.ReadModel };
        var candidate = new ArtifactMemberRoleSelectionFact
        {
            Id = new() { Value = "candidate:batch-card-id" },
            Subject = subject,
            Evidence = EvidenceAt("BatchCard.cs", 1),
            Definition = new()
            {
                Artifact = readModel,
                Role = ArtifactMemberRoleKind.Identifier,
                Member = member is null ? null : new() { Artifact = readModel, Name = member },
                Priority = 200,
                ObservationOrder = 1
            }
        };
        var facts = Artifact(
            ArtifactKind.ReadModel,
            "BatchCard",
            "View",
            GenerationSliceKind.StateView,
            1,
            properties: [Property("batchId", "Uuid") with { IsIdentifier = true }, Property("alternateId", "Uuid")]);

        var result = Generator.Generate(Snapshot(Completed(Adapter, [.. facts, candidate])), new() { Domain = "Banking" });

        result.Diagnostics.Select(diagnostic => diagnostic.Code).ShouldContain(GenerationDiagnosticCodes.ConflictingArtifactMemberRoleSelection);
        result.AdapterRun.Facts.Single(record => record.Fact.Id == candidate.Id).Disposition.ShouldEqual(GenerationFactDisposition.Conflicted);
        result.Source.ShouldContain("batchId Uuid key");
        result.Source.ShouldNotContain("alternateId Uuid key");
    }
}
