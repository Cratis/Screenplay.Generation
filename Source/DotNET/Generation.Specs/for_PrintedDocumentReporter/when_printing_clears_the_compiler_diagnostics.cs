// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Screenplay.Diagnostics;

namespace Cratis.Screenplay.Generation.for_PrintedDocumentReporter;

public class when_printing_clears_the_compiler_diagnostics : given.a_printed_document
{
    PrintedDocumentReportResult _result = null!;

    void Because()
    {
        var application = Compiled(DocumentText);
        var compiler = new given.a_fixed_compiler(application, "other text", [new(DiagnosticSeverity.Warning, "SP9999", "warning", application.Location)]);
        _result = new PrintedDocumentReporter(compiler, compiler).Report(Input);
    }

    [Fact]
    void should_report_the_warning_and_the_changed_text() =>
        _result.Report!.Observations.Select(observation => observation.Code).Order(StringComparer.Ordinal).ShouldEqual([GenerationDiagnosticCodes.UnstableRoundTrip, "SP9999"]);
}
