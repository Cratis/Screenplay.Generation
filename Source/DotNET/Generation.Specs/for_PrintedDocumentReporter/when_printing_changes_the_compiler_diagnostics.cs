// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Screenplay.Diagnostics;
using Cratis.Screenplay.Syntax;

namespace Cratis.Screenplay.Generation.for_PrintedDocumentReporter;

public class when_printing_changes_the_compiler_diagnostics : given.a_printed_document
{
    ApplicationSyntax _application = null!;
    PrintedDocumentReportResult _cleared = null!;
    PrintedDocumentReportResult _failed = null!;

    void Because()
    {
        _application = Compiled(DocumentText);
        _cleared = Report("other text", [Diagnostic(DiagnosticSeverity.Warning)], diagnostics => diagnostics.Clear());
        _failed = Report(DocumentText, [], diagnostics => diagnostics.Add(Diagnostic(DiagnosticSeverity.Error)));
    }

    [Fact]
    void should_keep_a_warning_that_is_cleared() =>
        _cleared.Report!.Observations.Select(observation => observation.Code).Order(StringComparer.Ordinal).ShouldEqual([GenerationDiagnosticCodes.UnstableRoundTrip, "SP9999"]);

    [Fact] void should_keep_the_meaning_when_an_error_is_added() => _failed.Report!.Meaning.ShouldNotBeEmpty();

    Diagnostic Diagnostic(DiagnosticSeverity severity) => new(severity, "SP9999", "message", _application.Location);

    PrintedDocumentReportResult Report(string printed, List<Diagnostic> diagnostics, Action<List<Diagnostic>> whenPrinting)
    {
        var compiler = new given.a_fixed_compiler(_application, printed, diagnostics, whenPrinting);
        return new PrintedDocumentReporter(compiler, compiler).Report(Input);
    }
}
