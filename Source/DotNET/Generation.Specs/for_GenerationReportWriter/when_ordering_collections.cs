// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;

namespace Cratis.Screenplay.Generation.for_GenerationReportWriter;

public class when_ordering_collections : given.a_report
{
    GenerationReport _report = null!;
    JsonElement _meaning;

    void Establish() => _report = WithMeaning(
        Meaning("command", "RegisterAccount", DefinitionOf(
            ("properties", ItemsOf(Member("owner"), Member("label"))),
            ("validations", ItemsOf(Validation("owner"), Validation("label"))),
            ("produces", ItemsOf(Event("OwnerRegistered"), Event("AccountOpened"))),
            ("reads", ItemsOf(Read("OwnerSummary"), Read("AccountSummary"))))),
        Meaning("query", "FindAccounts", DefinitionOf(
            ("returns", DefinitionOf(("type", Text("AccountSummary")))),
            ("parameters", ItemsOf(Member("owner"), Member("label"))))),
        Meaning("reducer", "BuildAccountSummary", DefinitionOf(
            ("readModel", Text("AccountSummary")),
            ("rules", ItemsOf(Event("OwnerRegistered"), Event("AccountOpened"))))),
        Meaning("specification", "AccountRegistration", DefinitionOf(
            ("steps", ItemsOf(Step("when", "command", "RegisterAccount"), Step("then", "event", "OwnerRegistered"), Step("then", "event", "AccountOpened"))))));

    void Because()
    {
        using var document = JsonDocument.Parse(GenerationReportWriter.Write(_report).AsMemory());
        _meaning = document.RootElement.GetProperty("meaning").Clone();
    }

    [Theory]
    [InlineData("command", "produces", "event", "AccountOpened", "OwnerRegistered")]
    [InlineData("command", "reads", "readModel", "AccountSummary", "OwnerSummary")]
    [InlineData("reducer", "rules", "event", "AccountOpened", "OwnerRegistered")]
    [InlineData("command", "validations", "property", "label", "owner")]
    void should_sort_unordered_entries(string kind, string array, string key, params string[] expected) =>
        Members(kind, array, key).ShouldEqual(expected);

    [Theory]
    [InlineData("command", "properties", "name", "owner", "label")]
    [InlineData("query", "parameters", "name", "owner", "label")]
    [InlineData("specification", "steps", "artifact", "RegisterAccount", "OwnerRegistered", "AccountOpened")]
    void should_preserve_ordered_entries(string kind, string array, string key, params string[] expected) =>
        Members(kind, array, key).ShouldEqual(expected);

    static GenerationReportMeaning Meaning(string kind, string name, GenerationReportObjectValue definition) => new()
    {
        Id = $"{kind}:Accounts.Open.Register.{name}",
        Kind = kind,
        SliceKind = kind == "query" || kind == "reducer" ? "stateView" : "stateChange",
        Definition = definition
    };

    static GenerationReportObjectValue Event(string name) => DefinitionOf(("event", Text(name)));

    static GenerationReportObjectValue Read(string name) => DefinitionOf(("readModel", Text(name)));

    static GenerationReportObjectValue Member(string name) => DefinitionOf(("name", Text(name)), ("type", Text("String")));

    static GenerationReportObjectValue Validation(string property) => DefinitionOf(("property", Text(property)), ("predicate", Text("NotEmpty")));

    static GenerationReportObjectValue Step(string phase, string kind, string artifact) =>
        DefinitionOf(("phase", Text(phase)), ("kind", Text(kind)), ("artifact", Text(artifact)));

    IEnumerable<string?> Members(string kind, string array, string key) => _meaning.EnumerateArray()
        .Single(item => item.GetProperty("kind").GetString() == kind).GetProperty("definition").GetProperty(array)
        .EnumerateArray().Select(item => item.GetProperty(key).GetString());
}
