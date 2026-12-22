// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_GenerationReport;

public class when_declarations_are_indistinguishable : given.a_colliding_fixture
{
    GenerationReportResult _result = null!;

    void Because() => _result = Report(WithFacts([.. NamedEvent("FirstOpened"), .. NamedEvent("SecondOpened")]));

    [Fact] void should_not_refuse_the_report() => _result.Refusals.ShouldBeEmpty();
    [Fact] void should_report_one_entry_with_the_plain_id() => Entries(_result, "event").Select(Id).ShouldContainOnly(["event:Accounts.Accounts.Open.Opened"]);

    GenerationFact[] NamedEvent(string subjectName)
    {
        var facts = Event(subjectName, "Open", Property("owner", "String"));
        var declared = (ArtifactFact)facts[0];
        return [declared with { Definition = declared.Definition with { Name = "Opened" } }, facts[1]];
    }
}
