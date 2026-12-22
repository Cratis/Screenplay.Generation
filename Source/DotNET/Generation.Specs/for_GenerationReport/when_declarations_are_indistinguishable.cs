// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_GenerationReport;

public class when_declarations_are_indistinguishable : given.a_colliding_fixture
{
    GenerationReportResult _result = null!;

    void Because() => _result = Report(WithFacts(Indistinguishable()));

    [Fact] void should_not_refuse_the_report() => _result.Refusals.ShouldBeEmpty();
    [Fact] void should_report_one_entry_with_the_plain_id() => Entries(_result, "query").Select(Id).ShouldContainOnly(["query:Accounts.Opening.View.All"]);

    [Fact]
    void should_link_both_queries_to_the_one_entry() =>
        (Links(_result)["artifact:AllAccounts"], Links(_result)["artifact:EveryAccount"]).ShouldEqual(("query:Accounts.Opening.View.All", "query:Accounts.Opening.View.All"));
}
