// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;

namespace Cratis.Screenplay.Generation.for_GenerationReport;

public class when_verification_fails : given.a_report_fixture
{
    GenerationReportResult _result = null!;

    void Because() => _result = Report(WithFacts(Event("AccountClosed", "Close", Property("accountId", "Uuid") with { IsIdentifier = true })));

    [Fact] void should_still_emit_the_report() => _result.Refusals.ShouldBeEmpty();
    [Fact] void should_keep_the_verification_error() => _result.Definition.Diagnostics.Select(diagnostic => diagnostic.Code).ShouldContain(GenerationDiagnosticCodes.DocumentDidNotCompile);
    [Fact] void should_report_the_verification_error() => _result.Report!.Observations.Select(observation => observation.Code).ShouldContain(GenerationDiagnosticCodes.DocumentDidNotCompile);

    [Fact] void should_not_link_any_fact() => Links(_result).Values.ShouldEachConformTo(link => link is null);
    [Fact] void should_have_no_meaning() => _result.Report!.Meaning.ShouldBeEmpty();
    [Fact] void should_have_no_semantic_fingerprint() => _result.Report!.Fingerprints.Semantic.ShouldBeNull();

    [Fact]
    void should_omit_meaning_and_its_fingerprint()
    {
        using var document = JsonDocument.Parse(Json(_result));
        var root = document.RootElement;
        (root.TryGetProperty("meaning", out _), root.GetProperty("fingerprints").TryGetProperty("semantic", out _)).ShouldEqual((false, false));
    }
}
