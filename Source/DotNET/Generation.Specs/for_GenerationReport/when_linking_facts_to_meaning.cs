// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_GenerationReport;

public class when_linking_facts_to_meaning : given.a_report_fixture
{
    GenerationFact[] _facts = null!;
    GenerationReportResult _result = null!;
    Dictionary<string, string?> _links = null!;

    void Establish()
    {
        var (status, _) = Concept("Status", GenerationPrimitiveKind.Text);
        _facts =
        [
            .. AllKinds(),
            new ConceptAttributeFact
            {
                Id = new() { Value = "attribute:status" },
                Subject = status,
                Evidence = EvidenceAt("Status.cs", 1),
                Definition = new() { Concept = status, Name = "sensitive", Reason = "Internal" }
            },
            .. Artifact(ArtifactKind.Query, "Orphan", "View", GenerationSliceKind.StateView, 9)
        ];
    }

    void Because()
    {
        _result = Report(WithFacts(_facts));
        _links = Links(_result);
    }

    [Fact]
    void should_link_every_represented_fact_of_printed_members() =>
        _result.Report!.Facts.Where(fact => fact.Disposition == GenerationReportDisposition.Represented && _links[fact.Id] is null).ShouldBeEmpty();

    [Fact]
    void should_link_each_fact_to_its_declaration() =>
        _facts.Where(fact => IsLinkable(fact) && !IsDeclaration(_links[fact.Id.Value], Expected(fact))).Select(fact => fact.Id.Value).ShouldBeEmpty();

    [Fact]
    void should_link_the_derived_validator_application() =>
        _result.Report!.Facts.Where(fact => fact.Origin == GenerationReportFactOrigin.Derived).Select(fact => _links[fact.Id])
            .Any(link => IsDeclaration(link, "command:Register")).ShouldBeTrue();

    [Fact]
    void should_not_link_omitted_or_provenance_only_facts() =>
        _result.Report!.Facts.Where(fact => fact.Disposition != GenerationReportDisposition.Represented && _links[fact.Id] is not null).ShouldBeEmpty();

    [Fact]
    void should_leave_the_omitted_query_and_the_validator_declaration_unlinked() =>
        (_links["artifact:Orphan"], _links["validator:register"]).ShouldEqual((null, null));

    static bool IsLinkable(GenerationFact fact) =>
        fact is not (ValidatorDeclarationFact or ValidatorApplicabilityFact or EntryPointFact or ValidationActivationFact) &&
        !fact.Id.Value.EndsWith(":Orphan", StringComparison.Ordinal);

    static bool IsDeclaration(string? link, string expected)
    {
        var parts = expected.Split(':');
        return link?.StartsWith($"{parts[0]}:", StringComparison.Ordinal) == true &&
            (link.EndsWith($".{parts[1]}", StringComparison.Ordinal) || link == expected);
    }

    static string Expected(GenerationFact fact)
    {
        if (fact is SpecificationScenarioFact or SpecificationStepFact or SpecificationValueFact)
        {
            return "specification:Registration";
        }

        var subject = fact is ArtifactPlacementFact placement ? placement.Artifact.Subject : fact.Subject;
        return new (string Name, string Kind)[]
        {
            ("Register", "command"), ("Registered", "event"), ("Account", "readModel"),
            ("GetAccount", "query"), ("UpdateAccount", "reducer"), ("Contact", "type")
        }.Where(entry => subject == SubjectOf(entry.Name)).Select(entry => $"{entry.Kind}:{entry.Name}").SingleOrDefault() ?? "concept:Status";
    }
}
