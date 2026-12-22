// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_GenerationReport;

public class when_linking_colliding_declarations : given.a_colliding_fixture
{
    Dictionary<string, string?> _queries = null!;
    Dictionary<string, string?> _events = null!;
    GenerationFact[] _facts = null!;

    void Because()
    {
        _facts = Colliding();
        _queries = Links(Report(WithFacts(_facts)));
        _events = Links(Report(WithFacts([.. NamedEvent("FirstOpened"), .. NamedEvent("SecondOpened")])));
    }

    [Fact] void should_link_all_facts_of_the_first_query_to_one_entry() => LinksOf("AllAccounts").Distinct().Count().ShouldEqual(1);
    [Fact] void should_link_all_facts_of_the_second_query_to_one_entry() => LinksOf("AllContacts").Distinct().Count().ShouldEqual(1);
    [Fact] void should_link_each_query_to_its_own_entry() => LinksOf("AllAccounts")[0].ShouldNotEqual(LinksOf("AllContacts")[0]);
    [Fact] void should_link_both_indistinguishable_events_to_the_one_entry() =>
        (_events["event:FirstOpened"], _events["event:SecondOpened"]).ShouldEqual(((string?)"event:Accounts.Accounts.Open.Opened", (string?)"event:Accounts.Accounts.Open.Opened"));

    string?[] LinksOf(string query) =>
        [.. _facts.Where(fact => fact.Subject == SubjectOf(query)).Select(fact => _queries[fact.Id.Value])];

    GenerationFact[] NamedEvent(string subjectName)
    {
        var facts = Event(subjectName, "Open", Property("owner", "String"));
        var declared = (ArtifactFact)facts[0];
        return [declared with { Definition = declared.Definition with { Name = "Opened" } }, facts[1]];
    }
}
