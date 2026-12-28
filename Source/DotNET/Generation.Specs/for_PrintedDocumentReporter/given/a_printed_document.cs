// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using Cratis.Screenplay.Printing;
using Cratis.Screenplay.Syntax;

namespace Cratis.Screenplay.Generation.for_PrintedDocumentReporter.given;

public class a_printed_document : for_GenerationReport.given.a_report_fixture
{
    protected const string EventFact = "event:OrderPlaced";
    protected const string PlacementFact = "placement:OrderPlaced";

    protected static readonly string DocumentText = Canonical(
        """
        domain Sales

        concept OrderId : Uuid

        policy Managers
          require role "Manager"

        module Sales
          feature Orders
            slice StateChange Place
              command PlaceOrder
                orderId OrderId identifier
                produces OrderPlaced
                  orderId = orderId

              event OrderPlaced
                orderId OrderId
        """);

    protected static readonly PrintedDeclarationLink EventLink = new()
    {
        Fact = new() { Value = EventFact },
        Kind = "event",
        Path = ["Sales", "Orders", "Place"],
        Name = "OrderPlaced"
    };

    protected static readonly GenerationDiagnostic Loss = new()
    {
        Code = "TEST0100",
        Severity = GenerationDiagnosticSeverity.Warning,
        Message = "loss",
        Facts = [new() { Value = EventFact }]
    };

    protected PrintedDocumentReporter Reporter = null!;
    protected PrintedDocumentReportInput Input = null!;

    void Establish()
    {
        Reporter = new();
        Input = new()
        {
            Source = DocumentText,
            Adapter = new()
            {
                Identity = Adapter,
                SourceLanguage = AdapterSourceLanguage.CSharp,
                Category = AdapterCategory.ApplicationFramework
            },
            Facts = [.. Event("OrderPlaced", "Place")],
            Links = [EventLink],
            ProvenanceOnly = [new() { Value = PlacementFact }]
        };
    }

    protected static PrintedDocumentDiagnostic At(GenerationReportStage stage, GenerationDiagnostic diagnostic) => new() { Stage = stage, Diagnostic = diagnostic };

    protected static GenerationReportFact Fact(PrintedDocumentReportResult result, string id) => result.Report!.Facts.Single(fact => fact.Id == id);

    protected static string[] Codes(PrintedDocumentReportResult result) => [.. result.Refusals.Select(refusal => refusal.Code).Distinct(StringComparer.Ordinal)];

    protected static string[] OmissionIds(PrintedDocumentReportResult result) => [.. result.Report!.Omissions.Select(omission => omission.Id)];

    /// <summary>
    /// Creates a reporter that lacks a part of the known syntax, as when the host loads a newer compiler.
    /// </summary>
    /// <param name="type">The syntax type to change.</param>
    /// <param name="member">The member to leave out, or null to leave out the whole type.</param>
    /// <returns>The reporter.</returns>
    protected static PrintedDocumentReporter Lacking(Type type, string? member = null)
    {
        var known = new Dictionary<Type, ImmutableArray<GenerationReportSyntaxMember>>(GenerationReportSyntaxCoverage.Types);
        if (member is null)
        {
            known.Remove(type);
        }
        else
        {
            known[type] = [.. known[type].Where(candidate => candidate.Name != member)];
        }

        return new(new ScreenplayPrinter(), new ScreenplayCompiler(), known);
    }

    protected static ApplicationSyntax Compiled(string source) => new ScreenplayCompiler().Compile(source).Value!;

    protected static string Canonical(string source) => new ScreenplayPrinter().Print(Compiled(source));
}
