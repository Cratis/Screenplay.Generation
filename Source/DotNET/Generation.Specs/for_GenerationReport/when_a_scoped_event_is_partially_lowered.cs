// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_GenerationReport;

public class when_a_scoped_event_is_partially_lowered : for_GenerationResolver.given.backend_scopes
{
    GenerationReportResult _result = null!;

    GenerationReportFact Event => _result.Report!.Facts.Single(fact => fact.Id == Id("event").Value);

    AdapterRunSnapshot _snapshot = null!;

    void Establish()
    {
        var key = Key(EventSubject, ArtifactKind.Event, First);
        GenerationFact[] facts = [Scope(First, "scope"), Artifact(key, "event", "CustomerRegistered"), Placement(key, "placement")];
        var admitted = Admit(facts);
        _snapshot = new AdapterRunSnapshot
        {
            Adapters =
            [
                new()
                {
                    Considered = true,
                    Probed = true,
                    Executed = true,
                    Descriptor = admitted.Snapshot.Descriptor,
                    Probe = new AdapterProbeApplicable(),
                    Execution = new AdapterExecutionCompleted { Contribution = admitted.Snapshot },
                    Disposition = AdapterRunDisposition.Admitted
                }
            ],
            Facts = [.. facts.Select(fact => new GenerationFactRecord { Fact = fact })]
        };
    }

    void Because() => _result = new ScreenplayDefinitionGenerator().GenerateReport(_snapshot, new() { Domain = "Banking" }, new());

    [Fact] void should_link_the_partially_lowered_event() => Event.Meaning.ShouldNotBeNull();

    [Fact]
    void should_explain_the_loss_with_an_unsupported_observation() =>
        _result.Report!.Observations.Any(observation => observation.Outcome == GenerationDiagnosticOutcome.Unsupported && observation.Facts.Contains(Event.Id)).ShouldBeTrue();
}
