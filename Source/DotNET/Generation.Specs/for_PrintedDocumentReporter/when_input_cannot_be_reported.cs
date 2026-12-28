// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_PrintedDocumentReporter;

public class when_input_cannot_be_reported : given.a_printed_document
{
    Dictionary<string, PrintedDocumentReportResult> _results = null!;

    void Because()
    {
        var unknown = new FactId { Value = "event:Unknown" };
        var lineage = new GenerationFactLineage { Producer = new() { Id = "rule", Version = "1" }, Inputs = [new() { Value = EventFact }], Evidence = [] };
        var cases = new Dictionary<string, PrintedDocumentReportInput>(StringComparer.Ordinal)
        {
            ["link-to-another-name"] = WithLinks(EventLink with { Name = "orderPlaced" }),
            ["link-to-another-kind"] = WithLinks(EventLink with { Kind = "command" }),
            ["link-to-another-path"] = WithLinks(EventLink with { Path = ["Sales", "Orders"] }),
            ["link-from-an-unknown-fact"] = WithLinks(EventLink, EventLink with { Fact = unknown }),
            ["link-without-a-path"] = WithLinks(EventLink with { Path = default }),
            ["link-with-a-null-segment"] = WithLinks(EventLink with { Path = ["Sales", null!, "Place"] }),
            ["links-to-two-declarations"] = WithLinks(EventLink, EventLink with { Kind = "command", Name = "PlaceOrder" }),
            ["link-and-provenance-only"] = Input with { ProvenanceOnly = [.. Input.Facts.Select(fact => fact.Id)] },
            ["unknown-provenance-only"] = Input with { ProvenanceOnly = [.. Input.ProvenanceOnly, unknown] },
            ["diagnostic-about-an-unknown-fact"] = WithDiagnostic(Loss with { Facts = [unknown] }),
            ["diagnostic-with-lineage"] = WithDiagnostic(Loss with { Lineage = lineage }),
            ["fact-without-an-id"] = Input with { Source = null, Links = [], ProvenanceOnly = [], Facts = [Input.Facts[0] with { Id = new() { Value = null! } }] },
            ["duplicate-fact"] = Input with { Facts = [.. Input.Facts, Input.Facts[0]] },
            ["text-without-exact-bytes"] = Input with { Source = DocumentText + "\uD800" }
        };
        _results = cases.ToDictionary(entry => entry.Key, entry => Reporter.Report(entry.Value), StringComparer.Ordinal);
    }

    [Theory]
    [InlineData("link-to-another-name", GenerationDiagnosticCodes.UnresolvedReportLink)]
    [InlineData("link-to-another-kind", GenerationDiagnosticCodes.UnresolvedReportLink)]
    [InlineData("link-to-another-path", GenerationDiagnosticCodes.UnresolvedReportLink)]
    [InlineData("link-from-an-unknown-fact", GenerationDiagnosticCodes.UnresolvedReportLink)]
    [InlineData("link-without-a-path", GenerationDiagnosticCodes.UnclassifiedReportValue)]
    [InlineData("link-with-a-null-segment", GenerationDiagnosticCodes.UnclassifiedReportValue)]
    [InlineData("links-to-two-declarations", GenerationDiagnosticCodes.DuplicateReportIdentity)]
    [InlineData("link-and-provenance-only", GenerationDiagnosticCodes.UnclassifiedReportValue)]
    [InlineData("unknown-provenance-only", GenerationDiagnosticCodes.UnresolvedReportLink)]
    [InlineData("diagnostic-about-an-unknown-fact", GenerationDiagnosticCodes.UnresolvedReportLink)]
    [InlineData("diagnostic-with-lineage", GenerationDiagnosticCodes.UnclassifiedReportValue)]
    [InlineData("fact-without-an-id", GenerationDiagnosticCodes.UnsafeReportValue)]
    [InlineData("duplicate-fact", GenerationDiagnosticCodes.DuplicateReportIdentity)]
    [InlineData("text-without-exact-bytes", GenerationDiagnosticCodes.UnsafeReportValue)]
    void should_refuse_the_report(string fixture, string code)
    {
        Codes(_results[fixture]).ShouldContain(code);
        (_results[fixture] is { Report: null, CanonicalBytes.IsEmpty: true, ReportBytes: null }).ShouldBeTrue();
    }

    PrintedDocumentReportInput WithLinks(params PrintedDeclarationLink[] links) => Input with { Links = [.. links] };

    PrintedDocumentReportInput WithDiagnostic(GenerationDiagnostic diagnostic) => Input with { Diagnostics = [At(GenerationReportStage.Lowering, diagnostic)] };
}
