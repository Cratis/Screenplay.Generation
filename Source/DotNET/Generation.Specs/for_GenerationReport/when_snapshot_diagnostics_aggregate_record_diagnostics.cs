// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_GenerationReport;

public class when_snapshot_diagnostics_aggregate_record_diagnostics : given.a_report_fixture
{
    const string ProbeCode = "RUN-BLOCKED";
    const string ExecutionCode = "RUN-FAILED";
    const string HostCode = "RUN-HOST";
    AdapterRunSnapshot _snapshot = null!;
    GenerationReportResult _result = null!;

    void Establish()
    {
        var probe = Diagnostic(ProbeCode, "Probe blocked the adapter");
        var execution = Diagnostic(ExecutionCode, "Execution failed for the adapter");
        var blocked = NonCompleted(
            "blocked",
            new AdapterProbeBlocked { Diagnostics = [probe] },
            new AdapterExecutionNotRun(),
            AdapterRunDisposition.Blocked);
        var failed = NonCompleted(
            "failed",
            new AdapterProbeApplicable(),
            new AdapterExecutionFailed { Diagnostics = [execution] },
            AdapterRunDisposition.ExecutionFailed);
        _snapshot = Snapshot(blocked, failed) with { Diagnostics = [probe, execution, Diagnostic(HostCode, "Host reported a project error")] };
    }

    void Because() => _result = Report(_snapshot);

    [Theory]
    [InlineData(ProbeCode, "blocked", GenerationReportStage.Probe)]
    [InlineData(ExecutionCode, "failed", GenerationReportStage.Execution)]
    void should_attribute_each_copy_to_its_adapter_stage(string code, string adapter, GenerationReportStage stage) =>
        _result.Report!.Observations.Where(observation => observation.Code == code).Select(observation => observation.Producer)
            .ShouldContain(new GenerationReportProducerReference { Adapter = new() { Id = adapter, Version = "1.0.0" }, Stage = stage });

    [Theory]
    [InlineData(ProbeCode)]
    [InlineData(ExecutionCode)]
    void should_not_emit_a_host_duplicate(string code) =>
        _result.Report!.Observations.Any(observation => observation.Code == code && observation.Producer.Stage == GenerationReportStage.Host).ShouldBeFalse();

    [Fact]
    void should_attribute_a_genuine_host_diagnostic_to_the_host() =>
        _result.Report!.Observations.Single(observation => observation.Code == HostCode).Producer
            .ShouldEqual(new GenerationReportProducerReference { Stage = GenerationReportStage.Host });

    static GenerationDiagnostic Diagnostic(string code, string message) => new() { Code = code, Severity = GenerationDiagnosticSeverity.Error, Message = message };
}
