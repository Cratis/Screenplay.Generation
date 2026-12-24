// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;
using System.Text.Json.Nodes;
using Cratis.Screenplay.Generation.for_GenerationReport.given;

namespace Cratis.Screenplay.Generation.for_GenerationReport;

public class when_validating_against_the_json_schema : conformance_vectors
{
    static readonly IReadOnlyDictionary<string, Action<JsonObject>> _mutations = new Dictionary<string, Action<JsonObject>>(StringComparer.Ordinal)
    {
        ["missing-version"] = report => report.Remove("schemaVersion"),
        ["different-version"] = report => report["schemaVersion"] = "1.0",
        ["unknown-root-member"] = report => report["unexpected"] = true,
        ["unknown-fact-purpose"] = report => Entry(report, "facts", "origin", "direct")["purpose"] = "unknown",
        ["direct-fact-with-inputs"] = report => Entry(report, "facts", "origin", "direct")["inputs"] = new JsonArray(),
        ["event-without-slice-kind"] = report => Entry(report, "meaning", "kind", "event").Remove("sliceKind"),
        ["omission-without-id"] = report => report["omissions"] = new JsonArray(new JsonObject { ["declaration"] = "policy:Managers", ["kind"] = "policy" }),
        ["omission-without-declaration"] = report => report["omissions"] = new JsonArray(new JsonObject { ["id"] = "policy:Managers", ["kind"] = "policy" }),
        ["omission-without-kind"] = report => report["omissions"] = new JsonArray(new JsonObject { ["id"] = "policy:Managers", ["declaration"] = "policy:Managers" }),
        ["omission-with-unknown-member"] = report => report["omissions"] = new JsonArray(new JsonObject
        {
            ["id"] = "policy:Managers", ["declaration"] = "policy:Managers", ["kind"] = "policy", ["content"] = "role"
        })
    };

    JsonElement _schema;
    json_schema_validator _validator = null!;
    IReadOnlyDictionary<string, IReadOnlyList<string>> _valid = null!;
    IReadOnlyDictionary<string, IReadOnlyList<string>> _invalid = null!;

    public static IEnumerable<TheoryDataRow<string>> Mutations => _mutations.Keys.Select(name => new TheoryDataRow<string>(name));

    void Establish()
    {
        using var schema = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(ContractDirectory, "generation-report.schema.json")));
        _schema = schema.RootElement.Clone();
        _validator = new(_schema);
    }

    void Because()
    {
        var vectors = CaseNames.ToDictionary(name => name, name => ReadVector(Path.Combine(VectorDirectory, name)), StringComparer.Ordinal);
        _valid = vectors.ToDictionary(pair => pair.Key, pair => _validator.Validate(pair.Value.Document()), StringComparer.Ordinal);
        var bytes = vectors["all-meaning-kinds"].Report;
        _invalid = _mutations.ToDictionary(pair => pair.Key, pair => ValidateMutation(bytes, pair.Value), StringComparer.Ordinal);
    }

    [Theory]
    [MemberData(nameof(Cases))]
    void should_accept_the_vector(string name) => _valid[name].ShouldBeEmpty();

    [Theory]
    [MemberData(nameof(Mutations))]
    void should_reject(string mutation) => _invalid[mutation].ShouldNotBeEmpty();

    [Theory]
    [InlineData(typeof(AdapterSourceLanguage), true, "adapterSourceLanguage")]
    [InlineData(typeof(AdapterCategory), true, "adapterCategory")]
    [InlineData(typeof(AdapterRunDisposition), false, "adapterOutcome")]
    [InlineData(typeof(GenerationReportDisposition), false, "disposition")]
    [InlineData(typeof(GenerationReportPurpose), false, "purpose")]
    [InlineData(typeof(GenerationReportFactOrigin), false, "directFact/properties/origin", "derivedFact/properties/origin")]
    [InlineData(typeof(EvidenceStrength), true, "evidenceStrength")]
    [InlineData(typeof(GenerationReportDocument), false, "authoredSource/properties/document", "generatedSource/properties/document")]
    [InlineData(typeof(GenerationDiagnosticSeverity), true, "observationSeverity")]
    [InlineData(typeof(GenerationDiagnosticOutcome), true, "observationOutcome")]
    [InlineData(typeof(GenerationReportCategory), false, "observationCategory")]
    [InlineData(typeof(GenerationReportStage), false, "adapterStage", "pipelineStage")]
    void should_list_the_wire_values_of(Type enumType, bool includesUnknown, params string[] paths)
    {
        var expected = Enum.GetNames(enumType).Where(name => includesUnknown || name != "Unknown")
            .Select(JsonNamingPolicy.CamelCase.ConvertName).Order(StringComparer.Ordinal);
        paths.SelectMany(WireValues).Order(StringComparer.Ordinal).ShouldEqual(expected);
    }

    static JsonObject Entry(JsonObject report, string section, string member, string value) =>
        report[section]!.AsArray().Select(entry => entry!.AsObject()).First(entry => entry[member]!.GetValue<string>() == value);

    IReadOnlyList<string> ValidateMutation(byte[] report, Action<JsonObject> change)
    {
        var mutated = JsonNode.Parse(report)!.AsObject();
        change(mutated);
        return _validator.Validate(JsonSerializer.SerializeToElement(mutated));
    }

    IEnumerable<string> WireValues(string path)
    {
        var definition = path.Split('/').Aggregate(_schema.GetProperty("$defs"), (node, member) => node.GetProperty(member));
        return definition.TryGetProperty("enum", out var values)
            ? values.EnumerateArray().Select(value => value.GetString()!)
            : [definition.GetProperty("const").GetString()!];
    }
}
