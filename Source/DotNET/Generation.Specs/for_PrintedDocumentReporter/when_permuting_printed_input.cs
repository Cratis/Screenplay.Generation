// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_PrintedDocumentReporter;

public class when_permuting_printed_input : given.a_printed_document
{
    PrintedDocumentReportResult _forward = null!;
    PrintedDocumentReportResult _reverse = null!;

    void Because()
    {
        var input = Input with
        {
            Diagnostics =
            [
                At(GenerationReportStage.Lowering, Loss),
                At(GenerationReportStage.Contribution, Loss with { Code = "TEST0101", Outcome = GenerationDiagnosticOutcome.Unsupported })
            ]
        };
        _forward = Reporter.Report(input);
        _reverse = Reporter.Report(input with { Facts = [.. input.Facts.Reverse()], Diagnostics = [.. input.Diagnostics.Reverse()], Links = [EventLink, EventLink] });
    }

    [Fact] void should_write_a_report() => _forward.Report.ShouldNotBeNull();
    [Fact] void should_write_identical_bytes() => _reverse.CanonicalBytes.AsSpan().SequenceEqual(_forward.CanonicalBytes.AsSpan()).ShouldBeTrue();
}
