// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_GenerationReport;

public class when_changing_represented_meaning : given.a_report_fixture
{
    Dictionary<string, (GenerationReportResult Original, GenerationReportResult Changed)> _runs = null!;

    void Because()
    {
        var original = Event("Registered", "Register", Property("name", "String"));
        var report = Report(WithFacts(original));
        var placement = (ArtifactPlacementFact)original[1];
        var allKinds = AllKinds();
        var allKindsReport = Report(WithFacts(allKinds));
        _runs = new(StringComparer.Ordinal)
        {
            ["property"] = (report, Report(WithFacts(Event("Registered", "Register", Property("owner", "String"))))),
            ["slice-kind"] = (report, Report(WithFacts(original[0], placement with { Placement = placement.Placement with { SliceKind = GenerationSliceKind.Translate } }))),
            ["enum-order"] = (Report(WithFacts(Enumeration("Open", "Closed"))), Report(WithFacts(Enumeration("Closed", "Open")))),
            ["validation-message"] = (allKindsReport, Report(WithFacts([.. allKinds.Select(fact => fact is ConceptValidationRuleFact rule
                ? rule with { Definition = rule.Definition with { Message = "Choose an allowed status" } }
                : fact)]))),
            ["reads-member"] = (allKindsReport, Report(WithFacts([.. allKinds.Select(fact => fact is RelationshipFact { Definition.Key.Kind: RelationshipKind.Reads } reads
                ? reads with { Definition = reads.Definition with { SourceMember = null } }
                : fact)]))),
            ["query-by"] = (allKindsReport, Report(WithFacts([.. allKinds.Select(fact => fact is ArtifactFact { Definition.Key.Kind: ArtifactKind.Query } query
                ? query with { Definition = query.Definition with { Properties = [query.Definition.Properties.Single() with { IsIdentifier = true }] } }
                : fact)]))),
            ["specification-literal"] = (allKindsReport, Report(WithFacts([.. allKinds.Select(fact => fact is SpecificationValueFact value
                ? value with { Definition = value.Definition with { Scalar = "Grace" } }
                : fact)])))
        };
    }

    [Theory]
    [InlineData("property")]
    [InlineData("slice-kind")]
    [InlineData("enum-order")]
    [InlineData("validation-message")]
    [InlineData("reads-member")]
    [InlineData("query-by")]
    [InlineData("specification-literal")]
    void should_change_the_semantic_fingerprint(string change) => (Semantic(_runs[change].Changed) != Semantic(_runs[change].Original)).ShouldBeTrue();
}
