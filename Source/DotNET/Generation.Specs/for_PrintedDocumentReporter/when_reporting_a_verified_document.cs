// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Cratis.Screenplay.Generation.for_PrintedDocumentReporter;

public class when_reporting_a_verified_document : given.a_printed_document
{
    PrintedDocumentReportResult _result = null!;
    JsonElement _json;

    void Because()
    {
        _result = Reporter.Report(Input);
        using var document = JsonDocument.Parse(_result.CanonicalBytes.AsMemory());
        _json = document.RootElement.Clone();
    }

    [Fact] void should_not_refuse() => _result.Refusals.ShouldBeEmpty();
    [Fact] void should_write_the_schema_version() => _json.GetProperty("schemaVersion").GetString().ShouldEqual("0.5");
    [Fact] void should_say_that_the_caller_stated_the_links() => _json.GetProperty("linkBasis").GetString().ShouldEqual("callerStated");
    [Fact] void should_link_the_fact_to_its_declaration() => Fact(_result, EventFact).Meaning.ShouldEqual("event:Sales.Orders.Place.OrderPlaced");
    [Fact] void should_represent_the_linked_fact() => Fact(_result, EventFact).Disposition.ShouldEqual(GenerationReportDisposition.Represented);
    [Fact] void should_only_report_the_provenance() => Fact(_result, PlacementFact).Disposition.ShouldEqual(GenerationReportDisposition.ReportOnly);
    [Fact] void should_have_a_semantic_fingerprint() => _result.Report!.Fingerprints.Semantic.ShouldNotBeNull();
    [Fact] void should_not_claim_that_the_adapter_was_probed() => _result.Report!.Adapters.Select(adapter => (adapter.Probed, adapter.Executed, adapter.Outcome)).ShouldEqual([(false, true, AdapterRunDisposition.Admitted)]);
    [Fact] void should_list_only_the_syntax_the_meaning_lacks() => OmissionIds(_result).ShouldEqual(["command:Sales.Orders.Place.PlaceOrder#produces.mappings", "policy:Managers"]);

    [Fact]
    void should_fingerprint_the_exact_text() =>
        _result.Report!.Fingerprints.GeneratedSource!.Value.ShouldEqual(Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(DocumentText))));
}
