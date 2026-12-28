// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_PrintedDocumentReporter;

public class when_nothing_explains_a_fact : given.a_printed_document
{
    Dictionary<string, PrintedDocumentReportResult> _results = null!;
    PrintedDocumentReportResult _explained = null!;

    void Because()
    {
        var input = Input with { ProvenanceOnly = [] };
        _results = new(StringComparer.Ordinal)
        {
            ["verified"] = Reporter.Report(input),
            ["not-verified"] = Reporter.Report(input with { Source = DocumentText + "\n\n\n" }),
            ["diagnostic-without-an-outcome"] = Reporter.Report(input with
            {
                Diagnostics = [At(GenerationReportStage.Lowering, Loss with { Facts = [new() { Value = PlacementFact }] })]
            })
        };
        _explained = Reporter.Report(Input);
    }

    [Theory]
    [InlineData("verified")]
    [InlineData("not-verified")]
    [InlineData("diagnostic-without-an-outcome")]
    void should_leave_the_fact_unresolved(string input) => Fact(_results[input], PlacementFact).Disposition.ShouldEqual(GenerationReportDisposition.Unresolved);

    [Theory]
    [InlineData("verified")]
    [InlineData("not-verified")]
    [InlineData("diagnostic-without-an-outcome")]
    void should_mark_only_that_fact(string input) => Marks(_results[input]).Single().Facts.ShouldContainOnly(PlacementFact);

    [Fact]
    void should_mark_it_as_an_unresolved_disposition()
    {
        var mark = Marks(_results["verified"]).Single();
        (mark.Producer.Stage, mark.Disposition, mark.Severity).ShouldEqual((GenerationReportStage.Disposition, GenerationReportDisposition.Unresolved, GenerationDiagnosticSeverity.Warning));
    }

    [Fact] void should_not_mark_explained_facts() => Marks(_explained).ShouldBeEmpty();

    static IEnumerable<GenerationReportObservation> Marks(PrintedDocumentReportResult result) =>
        result.Report!.Observations.Where(observation => observation.Code == GenerationDiagnosticCodes.UnexplainedReportFact);
}
