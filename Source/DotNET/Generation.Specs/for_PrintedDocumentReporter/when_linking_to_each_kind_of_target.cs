// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_PrintedDocumentReporter;

public class when_linking_to_each_kind_of_target : given.a_printed_document
{
    PrintedDocumentReportResult _concept = null!;
    PrintedDocumentReportResult _command = null!;
    PrintedDocumentReportResult _policy = null!;

    void Because()
    {
        _concept = Reporter.Report(Input with { Links = [EventLink with { Kind = "concept", Path = [], Name = "OrderId" }] });
        _command = Reporter.Report(Input with { Links = [EventLink with { Kind = "command", Name = "PlaceOrder" }] });
        _policy = Reporter.Report(Input with { Links = [EventLink with { Kind = "policy", Path = [], Name = "Managers" }] });
    }

    [Fact] void should_link_to_a_declaration_at_the_top_of_the_document() => Fact(_concept, EventFact).Meaning.ShouldEqual("concept:OrderId");
    [Fact] void should_link_to_a_declaration_in_a_slice() => Fact(_command, EventFact).Meaning.ShouldEqual("command:Sales.Orders.Place.PlaceOrder");

    [Fact] void should_link_to_an_omitted_declaration() => Fact(_policy, EventFact).Omission.ShouldEqual("policy:Managers");
    [Fact] void should_not_give_an_omitted_declaration_a_meaning() => Fact(_policy, EventFact).Meaning.ShouldBeNull();
    [Fact] void should_represent_the_fact_of_an_omitted_declaration() => Fact(_policy, EventFact).Disposition.ShouldEqual(GenerationReportDisposition.Represented);
}
