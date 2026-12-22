// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_GenerationReport;

public class when_queries_in_one_slice_share_a_name : given.a_report_fixture
{
    GenerationReportResult _result = null!;
    GeneratedScreenplayDefinition _definition = null!;

    void Because()
    {
        var snapshot = WithFacts(
            [
                .. Artifact(ArtifactKind.ReadModel, "Account", "View", GenerationSliceKind.StateView, 1, properties: [Property("owner", "String")]),
                .. Artifact(ArtifactKind.ReadModel, "Contact", "View", GenerationSliceKind.StateView, 2, properties: [Property("email", "String")]),
                .. NamedAll("AllAccounts", 3),
                .. NamedAll("AllContacts", 4),
                Relation(RelationshipKind.Returns, "AllAccounts", "Account"),
                Relation(RelationshipKind.Returns, "AllContacts", "Contact")
            ]);
        _definition = Generator.Generate(snapshot, Options);
        _result = Report(snapshot);
    }

    [Fact]
    void should_refuse_the_report_with_a_duplicate_meaning_id() =>
        _result.Refusals.Select(refusal => refusal.Code).ShouldContainOnly(GenerationDiagnosticCodes.DuplicateReportIdentity);

    [Fact] void should_not_return_a_report() => _result.Report.ShouldBeNull();

    [Fact]
    void should_return_the_definition_unchanged() =>
        (_result.Definition.Source, AdapterRunProjection(_result.Definition.Diagnostics))
            .ShouldEqual((_definition.Source, AdapterRunProjection(_definition.Diagnostics)));

    GenerationFact[] NamedAll(string subjectName, int line)
    {
        var facts = Artifact(ArtifactKind.Query, subjectName, "View", GenerationSliceKind.StateView, line);
        var query = (ArtifactFact)facts[0];
        return [query with { Definition = query.Definition with { Name = "All" } }, facts[1]];
    }
}
