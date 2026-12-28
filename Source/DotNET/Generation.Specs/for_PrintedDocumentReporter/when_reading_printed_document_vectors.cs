// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Cratis.Screenplay.Generation.for_GenerationReport.given;

namespace Cratis.Screenplay.Generation.for_PrintedDocumentReporter;

public class when_reading_printed_document_vectors : given.a_printed_document
{
    static readonly string _contract = Path.Combine(AppContext.BaseDirectory, "ReportContract", PrintedDocumentReport.CurrentSchemaVersion);
    static readonly string[] _realizationMembers = ["adapters", "facts", "observations", "projects", "rules"];
    static readonly IReadOnlyDictionary<string, Action<JsonObject>> _mutations = new Dictionary<string, Action<JsonObject>>(StringComparer.Ordinal)
    {
        ["generated-schema-version"] = report => report["schemaVersion"] = GenerationReport.CurrentSchemaVersion,
        ["missing-link-basis"] = report => report.Remove("linkBasis"),
        ["other-link-basis"] = report => report["linkBasis"] = "derived",
        ["unknown-root-member"] = report => report["unexpected"] = true
    };

    Dictionary<string, (byte[] Report, byte[]? Source, string Digest)> _actual = null!;
    Dictionary<string, (byte[] Report, byte[]? Source, string Digest)> _pinned = null!;
    json_schema_validator _validator = null!;

    void Establish()
    {
        using var schema = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(_contract, "generation-report.schema.json")));
        _validator = new(schema.RootElement.Clone());
    }

    void Because()
    {
        var cases = new Dictionary<string, PrintedDocumentReportInput>(StringComparer.Ordinal)
        {
            ["linked"] = Input with
            {
                Links = [EventLink, EventLink with { Fact = new() { Value = PlacementFact }, Kind = "policy", Path = [], Name = "Managers" }],
                ProvenanceOnly = [],
                Diagnostics = [At(GenerationReportStage.Lowering, Loss with { Outcome = GenerationDiagnosticOutcome.Unsupported })]
            },
            ["not-verified"] = Input with { Source = DocumentText + "\n\n\n" },
            ["without-document"] = Input with { Source = null }
        };
        _actual = cases.ToDictionary(entry => entry.Key, entry => Generate(entry.Value), StringComparer.Ordinal);
        foreach (var (name, vector) in _actual)
        {
            Export(name, vector);
        }

        _pinned = cases.Keys.ToDictionary(name => name, Read, StringComparer.Ordinal);
    }

    [Theory]
    [InlineData("linked")]
    [InlineData("not-verified")]
    [InlineData("without-document")]
    void should_write_the_pinned_bytes(string name)
    {
        Encoding.UTF8.GetString(_actual[name].Report).ShouldEqual(Encoding.UTF8.GetString(_pinned[name].Report));
        (_actual[name].Source ?? []).ShouldEqual(_pinned[name].Source ?? []);
        (_actual[name].Digest, $"{Digest(_pinned[name].Report)}\n").ShouldEqual((_pinned[name].Digest, _pinned[name].Digest));
    }

    [Theory]
    [InlineData("linked")]
    [InlineData("not-verified")]
    [InlineData("without-document")]
    void should_match_the_schema(string name) => _validator.Validate(Pinned(name)).ShouldBeEmpty();

    [Theory]
    [InlineData("generated-schema-version")]
    [InlineData("missing-link-basis")]
    [InlineData("other-link-basis")]
    [InlineData("unknown-root-member")]
    void should_reject(string mutation)
    {
        var report = JsonNode.Parse(_pinned["linked"].Report)!.AsObject();
        _mutations[mutation](report);
        _validator.Validate(JsonSerializer.SerializeToElement(report)).ShouldNotBeEmpty();
    }

    [Theory]
    [InlineData("linked")]
    [InlineData("not-verified")]
    [InlineData("without-document")]
    void should_recompute_the_fingerprints(string name)
    {
        var report = Pinned(name);
        var realization = new JsonObject();
        foreach (var member in _realizationMembers)
        {
            realization[member] = JsonNode.Parse(report.GetProperty(member).GetRawText());
        }

        Fingerprint(report, "realization").ShouldEqual(PrefixedDigest("cratis.screenplay.generation.realization/2\n", JsonSerializer.SerializeToElement(realization)));
        Fingerprint(report, "semantic").ShouldEqual(report.TryGetProperty("meaning", out var meaning) ? PrefixedDigest("cratis.screenplay.generation.meaning/1\n", meaning) : null);
        Fingerprint(report, "generatedSource").ShouldEqual(_pinned[name].Source is { } source ? Digest(source) : null);
    }

    static string? Fingerprint(JsonElement report, string name) =>
        report.GetProperty("fingerprints").TryGetProperty(name, out var fingerprint) ? fingerprint.GetProperty("value").GetString() : null;

    static string PrefixedDigest(string prefix, JsonElement value) => Digest([.. Encoding.UTF8.GetBytes(prefix), .. rfc8785_canonicalizer.Encode(value)]);

    static string Digest(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

    static (byte[] Report, byte[]? Source, string Digest) Read(string name)
    {
        var directory = Path.Combine(_contract, "vectors", name);
        var source = Path.Combine(directory, "source.play");
        return (
            File.ReadAllBytes(Path.Combine(directory, "report.json")),
            File.Exists(source) ? File.ReadAllBytes(source) : null,
            File.ReadAllText(Path.Combine(directory, "report.sha256")));
    }

    // The build output is never the pinned contract, so the actual files can always be written for review.
    static void Export(string name, (byte[] Report, byte[]? Source, string Digest) vector)
    {
        var directory = Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "printed-document-vectors", name)).FullName;
        File.WriteAllBytes(Path.Combine(directory, "report.json"), vector.Report);
        File.WriteAllText(Path.Combine(directory, "report.sha256"), vector.Digest);
        if (vector.Source is { } source)
        {
            File.WriteAllBytes(Path.Combine(directory, "source.play"), source);
        }
    }

    JsonElement Pinned(string name)
    {
        using var document = JsonDocument.Parse(_pinned[name].Report);
        return document.RootElement.Clone();
    }

    (byte[] Report, byte[]? Source, string Digest) Generate(PrintedDocumentReportInput input)
    {
        var result = Reporter.Report(input);
        return ([.. result.CanonicalBytes], input.Source is { } source ? Encoding.UTF8.GetBytes(source) : null, $"{result.ReportBytes!.Value}\n");
    }
}
