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
        _runs = new(StringComparer.Ordinal)
        {
            ["property"] = (report, Report(WithFacts(Event("Registered", "Register", Property("owner", "String"))))),
            ["slice-kind"] = (report, Report(WithFacts(original[0], placement with { Placement = placement.Placement with { SliceKind = GenerationSliceKind.Translate } }))),
            ["enum-order"] = (Report(WithFacts(Enumeration("Open", "Closed"))), Report(WithFacts(Enumeration("Closed", "Open"))))
        };
    }

    [Theory]
    [InlineData("property")]
    [InlineData("slice-kind")]
    [InlineData("enum-order")]
    void should_change_the_semantic_fingerprint(string change) => (Semantic(_runs[change].Changed) != Semantic(_runs[change].Original)).ShouldBeTrue();
}
