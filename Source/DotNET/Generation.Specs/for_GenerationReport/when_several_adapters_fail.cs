// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_GenerationReport;

public class when_several_adapters_fail : given.a_report_fixture
{
    const string FailureCode = "RUN-FAILED";
    AdapterRunSnapshot _snapshot = null!;
    GenerationReportResult _result = null!;

    void Establish() => _snapshot = Snapshot(Failed("adapter:first"), Failed("adapter:second"));

    void Because() => _result = Report(_snapshot);

    [Fact]
    void should_keep_one_observation_per_adapter_producer() =>
        Failures.Select(observation => (observation.Producer.Adapter!.Id, observation.Producer.Stage))
            .ShouldContainOnly(("adapter:first", GenerationReportStage.Execution), ("adapter:second", GenerationReportStage.Execution));

    [Theory]
    [InlineData("adapter:first")]
    [InlineData("adapter:second")]
    void should_present_each_adapters_message(string adapter)
    {
        var observation = Failures.Single(observation => observation.Producer.Adapter?.Id == adapter);
        _result.Presentation.Where(entry => entry.ObservationId == observation.Id).Select(entry => entry.Message)
            .ShouldContainOnly(FailureMessage(adapter));
    }

    IEnumerable<GenerationReportObservation> Failures => _result.Report!.Observations.Where(observation => observation.Code == FailureCode);

    static AdapterRunRecord Failed(string id) => NonCompleted(
        id,
        new AdapterProbeApplicable(),
        new AdapterExecutionFailed
        {
            Diagnostics = [new() { Code = FailureCode, Severity = GenerationDiagnosticSeverity.Error, Message = FailureMessage(id) }]
        },
        AdapterRunDisposition.ExecutionFailed);

    static string FailureMessage(string id) => $"Execution failed for {id}";
}
