// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_GenerationReport;

public class when_linking_colliding_declarations : given.a_colliding_fixture
{
    Dictionary<string, string?> _queries = null!;
    Dictionary<string, string> _returns = null!;
    Exception _forged = null!;
    Dictionary<string, string?> _identical = null!;
    GenerationFact[] _facts = null!;

    void Because()
    {
        _facts = Colliding();
        var result = Report(WithFacts(_facts));
        _queries = Links(result);
        _returns = Entries(result, "query").ToDictionary(Id, entry => entry.GetProperty("definition").GetProperty("returns").GetProperty("type").GetString()!, StringComparer.Ordinal);
        _forged = Catch.Exception<ArgumentException>(() => GenerationReportWriter.Write(WithForgedDigest(result.Report!, _queries["artifact:AllAccounts"]!)));
        _identical = Links(Report(WithFacts(Indistinguishable())));
    }

    [Fact] void should_link_all_facts_of_the_first_query_to_one_entry() => LinksOf("AllAccounts").Distinct().Count().ShouldEqual(1);
    [Fact] void should_link_all_facts_of_the_second_query_to_one_entry() => LinksOf("AllContacts").Distinct().Count().ShouldEqual(1);
    [Fact] void should_link_each_query_to_its_own_entry() => LinksOf("AllAccounts")[0].ShouldNotEqual(LinksOf("AllContacts")[0]);
    [Fact] void should_link_the_first_query_to_the_entry_returning_accounts() => _returns[LinksOf("AllAccounts")[0]!].ShouldEqual("Account");
    [Fact] void should_link_the_second_query_to_the_entry_returning_contacts() => _returns[LinksOf("AllContacts")[0]!].ShouldEqual("Contact");
    [Fact] void should_refuse_a_content_suffix_that_does_not_match_the_entry() => _forged.Message.ShouldContain(GenerationDiagnosticCodes.UnsafeReportValue);
    [Fact] void should_link_both_indistinguishable_queries_to_the_one_entry() =>
        (_identical["artifact:AllAccounts"], _identical["artifact:EveryAccount"]).ShouldEqual(("query:Accounts.Opening.View.All", "query:Accounts.Opening.View.All"));

    string?[] LinksOf(string query) =>
        [.. _facts.Where(fact => fact.Subject == SubjectOf(query)).Select(fact => _queries[fact.Id.Value])];

    static GenerationReport WithForgedDigest(GenerationReport report, string id)
    {
        var forged = id[..(id.IndexOf('~') + 1)] + new string('0', 64);
        return report with
        {
            Meaning = [.. report.Meaning.Select(entry => entry.Id == id ? entry with { Id = forged } : entry)],
            Facts = [.. report.Facts.Select(fact => fact.Meaning == id ? fact with { Meaning = forged } : fact)]
        };
    }
}
