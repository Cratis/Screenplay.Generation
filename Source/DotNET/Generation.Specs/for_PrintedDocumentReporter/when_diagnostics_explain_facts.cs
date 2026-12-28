// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_PrintedDocumentReporter;

public class when_diagnostics_explain_facts : given.a_printed_document
{
    static readonly GenerationDiagnostic _aboutPlacement = Loss with { Facts = [new() { Value = PlacementFact }] };

    PrintedDocumentReportResult _represented = null!;
    Dictionary<GenerationDiagnosticOutcome, PrintedDocumentReportResult> _unlinked = null!;
    PrintedDocumentReportResult _shared = null!;

    void Because()
    {
        _represented = Reporter.Report(Input with { Diagnostics = [At(GenerationReportStage.Lowering, Loss with { Outcome = GenerationDiagnosticOutcome.Unsupported })] });
        GenerationDiagnosticOutcome[] outcomes = [GenerationDiagnosticOutcome.Unsupported, GenerationDiagnosticOutcome.Conflict, GenerationDiagnosticOutcome.Unknown];
        _unlinked = outcomes.ToDictionary(outcome => outcome, outcome => Reporter.Report(Input with
        {
            Links = [],
            Diagnostics = [At(GenerationReportStage.Lowering, Loss with { Outcome = outcome })]
        }));
        _shared = Reporter.Report(Input with
        {
            Links = [],
            ProvenanceOnly = [],
            Diagnostics =
            [
                At(GenerationReportStage.Contribution, Loss with { Outcome = GenerationDiagnosticOutcome.Unsupported }),
                At(GenerationReportStage.Lowering, _aboutPlacement with { Outcome = GenerationDiagnosticOutcome.Conflict })
            ]
        });
    }

    [Fact] void should_keep_a_linked_fact_with_a_loss_represented() => Fact(_represented, EventFact).Disposition.ShouldEqual(GenerationReportDisposition.Represented);
    [Fact] void should_name_the_fact_in_the_loss() => _represented.Report!.Observations.Single(observation => observation.Code == Loss.Code).Facts.Single().ShouldEqual(EventFact);

    [Theory]
    [InlineData(GenerationDiagnosticOutcome.Unsupported, GenerationReportDisposition.NotRepresented)]
    [InlineData(GenerationDiagnosticOutcome.Conflict, GenerationReportDisposition.Unresolved)]
    [InlineData(GenerationDiagnosticOutcome.Unknown, GenerationReportDisposition.Unresolved)]
    void should_derive_the_disposition_of_a_fact_without_a_link(GenerationDiagnosticOutcome outcome, GenerationReportDisposition disposition) =>
        Fact(_unlinked[outcome], EventFact).Disposition.ShouldEqual(disposition);

    [Fact]
    void should_use_the_outcome_of_each_diagnostic_that_shares_a_code() =>
        (Fact(_shared, EventFact).Disposition, Fact(_shared, PlacementFact).Disposition).ShouldEqual((GenerationReportDisposition.NotRepresented, GenerationReportDisposition.Unresolved));

    [Fact]
    void should_name_the_adapter_only_for_its_own_stages() =>
        _shared.Report!.Observations.Where(observation => observation.Code == Loss.Code)
            .Select(observation => (observation.Producer.Stage, observation.Producer.Adapter?.Id)).OrderBy(producer => producer.Stage)
            .ShouldEqual([(GenerationReportStage.Contribution, Adapter.Id), (GenerationReportStage.Lowering, null)]);
}
