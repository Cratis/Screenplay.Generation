// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text;

namespace Cratis.Screenplay.Generation.for_GenerationReport.given;

public class a_report_fixture : for_ScreenplayDefinitionGenerator.given.snapshot_omissions
{
    protected static readonly ScreenplayGenerationOptions Options = new() { Domain = "Banking" };
    protected static readonly GenerationDiagnostic ContributionNote = new()
    {
        Code = "TEST0001",
        Severity = GenerationDiagnosticSeverity.Warning,
        Message = "note"
    };

    protected GenerationReportResult Report(AdapterRunSnapshot snapshot) => Generator.GenerateReport(snapshot, Options, new());

    protected AdapterRunSnapshot Realized(string id = "legacy-1", int line = 5) => Snapshot(Completed(
        Adapter,
        [.. Event("AccountOpened", "Open"), .. LegacyDocument(id, Document, line)],
        [ContributionNote with { Facts = [new FactId { Value = "event:AccountOpened" }] }]));

    protected static string Json(GenerationReportResult result) => Encoding.UTF8.GetString(result.CanonicalBytes.AsSpan());

    protected static (GenerationReportFingerprints? Embedded, GenerationReportFingerprint? Detached) Fingerprints(GenerationReportResult result) =>
        (result.Report?.Fingerprints, result.ReportBytes);
}
