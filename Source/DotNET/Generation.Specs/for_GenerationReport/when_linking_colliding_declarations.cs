// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_GenerationReport;

public class when_linking_colliding_declarations : given.a_colliding_fixture
{
    Dictionary<string, string?> _queries = null!;
    Dictionary<string, string> _returns = null!;
    GenerationFact[] _facts = null!;

    void Establish() => _facts = Colliding();

    void Because()
    {
        var result = Report(WithFacts(_facts));
        _queries = Links(result);
        _returns = Entries(result, "query").ToDictionary(Id, entry => entry.GetProperty("definition").GetProperty("returns").GetProperty("type").GetString()!, StringComparer.Ordinal);
    }

    [Fact] void should_link_all_facts_of_the_first_query_to_one_entry() => LinksOf("AllAccounts").Distinct().Count().ShouldEqual(1);
    [Fact] void should_link_all_facts_of_the_second_query_to_one_entry() => LinksOf("AllContacts").Distinct().Count().ShouldEqual(1);
    [Fact] void should_link_each_query_to_its_own_entry() => LinksOf("AllAccounts")[0].ShouldNotEqual(LinksOf("AllContacts")[0]);
    [Fact] void should_link_the_first_query_to_the_entry_returning_accounts() => _returns[LinksOf("AllAccounts")[0]!].ShouldEqual("Account");
    [Fact] void should_link_the_second_query_to_the_entry_returning_contacts() => _returns[LinksOf("AllContacts")[0]!].ShouldEqual("Contact");

    string?[] LinksOf(string query) =>
        [.. _facts.Where(fact => fact.Subject == SubjectOf(query)).Select(fact => _queries[fact.Id.Value])];
}
