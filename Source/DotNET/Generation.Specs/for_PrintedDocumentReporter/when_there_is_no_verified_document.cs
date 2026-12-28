// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Cratis.Screenplay.Generation.for_PrintedDocumentReporter;

public class when_there_is_no_verified_document : given.a_printed_document
{
    static readonly IReadOnlyDictionary<string, string?> _sources = new Dictionary<string, string?>(StringComparer.Ordinal)
    {
        ["none"] = null,
        ["invalid"] = "this is not a document",
        ["not-canonical"] = DocumentText + "\n\n\n"
    };

    Dictionary<string, PrintedDocumentReportResult> _results = null!;

    void Because() => _results = _sources.ToDictionary(entry => entry.Key, entry => Reporter.Report(Input with { Source = entry.Value }), StringComparer.Ordinal);

    [Theory]
    [InlineData("none")]
    [InlineData("invalid")]
    [InlineData("not-canonical")]
    void should_leave_the_linked_fact_unresolved(string source) =>
        (Fact(_results[source], EventFact) is { Disposition: GenerationReportDisposition.Unresolved, Meaning: null, Omission: null }).ShouldBeTrue();

    [Theory]
    [InlineData("none")]
    [InlineData("invalid")]
    [InlineData("not-canonical")]
    void should_say_nothing_about_meaning(string source) =>
        (_results[source].Report is { Meaning.IsEmpty: true, Omissions.IsEmpty: true, Fingerprints.Semantic: null }).ShouldBeTrue();

    [Theory]
    [InlineData("invalid", GenerationDiagnosticCodes.DocumentDidNotCompile)]
    [InlineData("not-canonical", GenerationDiagnosticCodes.UnstableRoundTrip)]
    void should_report_why_at_the_verification_stage(string source, string code) =>
        _results[source].Report!.Observations.Single(observation => observation.Code == code).Producer.Stage.ShouldEqual(GenerationReportStage.Verification);

    [Theory]
    [InlineData("invalid")]
    [InlineData("not-canonical")]
    void should_still_fingerprint_the_text(string source) =>
        _results[source].Report!.Fingerprints.GeneratedSource!.Value.ShouldEqual(Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(_sources[source]!))));

    [Fact]
    void should_have_no_source_fingerprint_without_a_document()
    {
        using var document = JsonDocument.Parse(_results["none"].CanonicalBytes.AsMemory());
        (_results["none"].Report!.Fingerprints.GeneratedSource is null, document.RootElement.GetProperty("fingerprints").TryGetProperty("generatedSource", out _)).ShouldEqual((true, false));
    }
}
