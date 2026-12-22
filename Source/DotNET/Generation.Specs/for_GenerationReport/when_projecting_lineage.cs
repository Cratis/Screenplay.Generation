// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_GenerationReport;

public class when_projecting_lineage : for_GenerationFactDerivation.given.occurrence_omissions
{
    OccurrenceOmissionDiagnosticFact _preferred = null!;
    OccurrenceOmissionDiagnosticFact _other = null!;
    string[] _lineageOnly = [];

    void Establish()
    {
        _preferred = Candidate("registration", OmissionDiagnosticEvidencePreference.IdentityConfiguration);
        _other = Candidate("projection");
    }

    void Because()
    {
        var result = new ScreenplayDefinitionGenerator().GenerateReport(
            OmissionSnapshot(CandidateFacts(_preferred, _other)), new() { Domain = "Diagnostics" }, new());
        var report = result.Report ?? throw new InvalidOperationException(string.Join("; ", result.Refusals.Select(refusal => $"{refusal.Code}: {refusal.Message}")));
        var observation = report.Observations.Single(observation => observation.Code == _preferred.Definition.Diagnostic.Code);
        _lineageOnly = [.. observation.Lineage!.Inputs.Except(observation.Facts, StringComparer.Ordinal)
            .Join(report.Facts, id => id, fact => fact.Id, (id, _) => id, StringComparer.Ordinal)];
    }

    [Fact]
    void should_link_the_observation_to_additional_facts_through_lineage() =>
        _lineageOnly.ShouldContainOnly(_other.Id.Value, OmissionObservation(_other).Id.Value, _preferred.Id.Value);
}
