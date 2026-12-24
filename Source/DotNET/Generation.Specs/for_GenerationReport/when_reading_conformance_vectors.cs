// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Cratis.Screenplay.Generation.for_GenerationReport.given;

namespace Cratis.Screenplay.Generation.for_GenerationReport;

public class when_reading_conformance_vectors : conformance_vectors
{
    static readonly string[] _realizationMembers = ["adapters", "facts", "observations", "projects", "rules"];

    IReadOnlyDictionary<string, Vector> _actual = null!;
    IReadOnlyDictionary<string, Vector> _pinned = null!;

    void Because()
    {
        _actual = CaseNames.ToDictionary(name => name, GenerateVector, StringComparer.Ordinal);
        if (Environment.GetEnvironmentVariable("GENERATION_REPORT_VECTORS_OUTPUT") is { Length: > 0 } output)
        {
            ExportVectors(output, _actual);
        }

        var directories = Directory.Exists(VectorDirectory) ? Directory.GetDirectories(VectorDirectory) : [];
        _pinned = directories.ToDictionary(directory => Path.GetFileName(directory), ReadVector, StringComparer.Ordinal);
    }

    [Fact] void should_load_at_least_one_vector() => _pinned.Count.ShouldBeGreaterThan(0);
    [Fact] void should_have_a_directory_for_every_case_and_no_other() => _pinned.Keys.Order(StringComparer.Ordinal).ShouldEqual(CaseNames.Order(StringComparer.Ordinal));

    [Theory]
    [MemberData(nameof(Cases))]
    void should_reproduce_the_pinned_bytes(string name) => _actual[name].Report.AsSpan().SequenceEqual(_pinned[name].Report).ShouldBeTrue();

    [Theory]
    [MemberData(nameof(Cases))]
    void should_reproduce_the_pinned_source(string name) => _actual[name].Source.AsSpan().SequenceEqual(_pinned[name].Source).ShouldBeTrue();

    [Theory]
    [MemberData(nameof(Cases))]
    void should_match_the_pinned_report_digest(string name)
    {
        var pinned = Encoding.UTF8.GetString(_pinned[name].Digest);
        (Encoding.UTF8.GetString(_actual[name].Digest), $"{Digest(_pinned[name].Report)}\n").ShouldEqual((pinned, pinned));
    }

    [Theory]
    [MemberData(nameof(Cases))]
    void should_recompute_the_realization_fingerprint(string name)
    {
        var report = _pinned[name].Document();
        var realization = new JsonObject();
        foreach (var member in _realizationMembers)
        {
            realization[member] = JsonNode.Parse(report.GetProperty(member).GetRawText());
        }

        var bytes = rfc8785_canonicalizer.Encode(JsonSerializer.SerializeToElement(realization));
        Fingerprint(report, "realization").ShouldEqual(("realization-jcs-sha256", 2, PrefixedDigest("cratis.screenplay.generation.realization/2\n", bytes)));
    }

    [Theory]
    [MemberData(nameof(Cases))]
    void should_recompute_the_semantic_fingerprint_when_present(string name)
    {
        var report = _pinned[name].Document();
        var expected = report.TryGetProperty("meaning", out var meaning)
            ? ("meaning-jcs-sha256", 1, PrefixedDigest("cratis.screenplay.generation.meaning/1\n", rfc8785_canonicalizer.Encode(meaning)))
            : ((string?, int, string?))default;
        Fingerprint(report, "semantic").ShouldEqual(expected);
    }

    [Theory]
    [MemberData(nameof(Cases))]
    void should_recompute_the_generated_source_fingerprint(string name) =>
        Fingerprint(_pinned[name].Document(), "generatedSource").ShouldEqual(("play-utf8-sha256", 1, Digest(_pinned[name].Source)));

    [Theory]
    [MemberData(nameof(Cases))]
    void should_keep_the_embedded_fingerprints_of_the_previous_schema(string name)
    {
        var previous = ReadVector(Path.Combine(AppContext.BaseDirectory, "ReportContract", "0.3", "vectors", name)).Document();
        var current = _actual[name].Document();
        string[] fingerprints = ["semantic", "realization", "generatedSource"];
        fingerprints.Select(fingerprint => Fingerprint(current, fingerprint))
            .ShouldEqual(fingerprints.Select(fingerprint => Fingerprint(previous, fingerprint)));
    }

    [Fact]
    void should_cover_every_meaning_kind() => Sections("meaning").Select(entry => entry.GetProperty("kind").GetString())
        .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)
        .ShouldEqual(["command", "concept", "event", "query", "readModel", "reducer", "specification", "type"]);

    [Fact]
    void should_cover_direct_and_derived_facts() => Sections("facts").Select(fact => fact.GetProperty("origin").GetString())
        .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ShouldEqual(["derived", "direct"]);

    [Fact]
    void should_cover_a_report_without_meaning() => _pinned.Values.Select(vector => vector.Document()).Any(report => !report.TryGetProperty("meaning", out _)).ShouldBeTrue();

    static (string? Algorithm, int Version, string? Value) Fingerprint(JsonElement report, string name) =>
        report.GetProperty("fingerprints").TryGetProperty(name, out var fingerprint)
            ? (fingerprint.GetProperty("algorithm").GetString(), fingerprint.GetProperty("version").GetInt32(), fingerprint.GetProperty("value").GetString())
            : default;

    static string PrefixedDigest(string prefix, byte[] bytes) => Digest([.. Encoding.UTF8.GetBytes(prefix), .. bytes]);

    static string Digest(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

    IEnumerable<JsonElement> Sections(string name) => _pinned.Values.Select(vector => vector.Document())
        .Where(report => report.TryGetProperty(name, out _)).SelectMany(report => report.GetProperty(name).EnumerateArray());
}
