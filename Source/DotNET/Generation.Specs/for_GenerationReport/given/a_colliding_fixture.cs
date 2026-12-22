// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;

namespace Cratis.Screenplay.Generation.for_GenerationReport.given;

public class a_colliding_fixture : a_report_fixture
{
    protected GenerationFact[] Colliding(string first = "AllAccounts", string second = "AllContacts", string secondName = "All") =>
    [
        .. Artifact(ArtifactKind.ReadModel, "Account", "View", GenerationSliceKind.StateView, 1, properties: [Property("owner", "String")]),
        .. Artifact(ArtifactKind.ReadModel, "Contact", "View", GenerationSliceKind.StateView, 2, properties: [Property("email", "String")]),
        .. NamedQuery(first, "All", 3),
        .. NamedQuery(second, secondName, 4),
        Relation(RelationshipKind.Returns, first, "Account"),
        Relation(RelationshipKind.Returns, second, "Contact")
    ];

    protected static JsonElement[] Entries(GenerationReportResult result, string kind) =>
        [.. Meaning(result).EnumerateArray().Where(entry => entry.GetProperty("kind").GetString() == kind)];

    protected static string Id(JsonElement entry) => entry.GetProperty("id").GetString()!;

    protected GenerationFact[] Indistinguishable() =>
    [
        .. Artifact(ArtifactKind.ReadModel, "Account", "View", GenerationSliceKind.StateView, 1, properties: [Property("owner", "String")]),
        .. NamedQuery("AllAccounts", "All", 2),
        .. NamedQuery("EveryAccount", "All", 3),
        Relation(RelationshipKind.Returns, "AllAccounts", "Account"),
        Relation(RelationshipKind.Returns, "EveryAccount", "Account")
    ];

    GenerationFact[] NamedQuery(string subjectName, string name, int line)
    {
        var facts = Artifact(ArtifactKind.Query, subjectName, "View", GenerationSliceKind.StateView, line);
        var query = (ArtifactFact)facts[0];
        return [query with { Definition = query.Definition with { Name = name } }, facts[1]];
    }
}
