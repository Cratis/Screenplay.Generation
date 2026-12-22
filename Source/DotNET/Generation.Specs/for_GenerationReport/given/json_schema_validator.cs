// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;
using System.Text.RegularExpressions;

namespace Cratis.Screenplay.Generation.for_GenerationReport.given;

/// <summary>Checks the JSON Schema subset used by the generation report contract.</summary>
sealed class json_schema_validator
{
    const string DefinitionPrefix = "#/$defs/";

    static readonly HashSet<string> _keywords =
    [
        "$schema", "$id", "title", "description", "$defs", "$ref", "type", "const", "enum", "properties",
        "additionalProperties", "required", "items", "anyOf", "pattern", "minimum"
    ];

    readonly JsonElement _schema;

    public json_schema_validator(JsonElement schema)
    {
        CheckKeywords(schema, "#");
        _schema = schema;
    }

    public IReadOnlyList<string> Validate(JsonElement value) => Errors(_schema, value, "$");

    static void CheckKeywords(JsonElement schema, string path)
    {
        foreach (var member in schema.EnumerateObject())
        {
            var memberPath = $"{path}/{member.Name}";
            if (!_keywords.Contains(member.Name))
            {
                throw new InvalidDataException($"{memberPath}: unsupported schema keyword.");
            }

            switch (member.Name)
            {
                case "$defs" or "properties":
                    foreach (var child in member.Value.EnumerateObject())
                    {
                        CheckKeywords(child.Value, $"{memberPath}/{child.Name}");
                    }

                    break;
                case "items":
                    CheckKeywords(member.Value, memberPath);
                    break;
                case "anyOf":
                    var index = 0;
                    foreach (var choice in member.Value.EnumerateArray())
                    {
                        CheckKeywords(choice, $"{memberPath}/{index++}");
                    }

                    break;
            }
        }
    }

    static bool IsType(string type, JsonElement value) => type switch
    {
        "object" => value.ValueKind == JsonValueKind.Object,
        "array" => value.ValueKind == JsonValueKind.Array,
        "string" => value.ValueKind == JsonValueKind.String,
        "boolean" => value.ValueKind is JsonValueKind.True or JsonValueKind.False,
        "integer" => value.ValueKind == JsonValueKind.Number && value.TryGetDecimal(out var number) && number == decimal.Truncate(number),
        "number" => value.ValueKind == JsonValueKind.Number,
        "null" => value.ValueKind == JsonValueKind.Null,
        _ => throw new InvalidDataException($"Unsupported schema type '{type}'.")
    };

    static bool MatchesType(JsonElement type, JsonElement value) => type.ValueKind == JsonValueKind.Array
        ? type.EnumerateArray().Any(name => IsType(name.GetString()!, value))
        : IsType(type.GetString()!, value);

    static void CheckScalar(JsonElement node, JsonElement value, string path, List<string> errors)
    {
        if (node.TryGetProperty("const", out var constant) && !JsonElement.DeepEquals(constant, value))
        {
            errors.Add($"{path}: is not {constant.GetRawText()}");
        }

        if (node.TryGetProperty("enum", out var allowed) && !allowed.EnumerateArray().Any(choice => JsonElement.DeepEquals(choice, value)))
        {
            errors.Add($"{path}: is not one of {allowed.GetRawText()}");
        }

        if (value.ValueKind == JsonValueKind.String && node.TryGetProperty("pattern", out var pattern) &&
            !Regex.IsMatch(value.GetString()!, pattern.GetString()!, RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1)))
        {
            errors.Add($"{path}: does not match {pattern.GetRawText()}");
        }

        if (value.ValueKind == JsonValueKind.Number && node.TryGetProperty("minimum", out var minimum) && value.GetDecimal() < minimum.GetDecimal())
        {
            errors.Add($"{path}: is less than {minimum.GetRawText()}");
        }
    }

    List<string> Errors(JsonElement node, JsonElement value, string path)
    {
        var errors = new List<string>();
        Check(node, value, path, errors);
        return errors;
    }

    void Check(JsonElement node, JsonElement value, string path, List<string> errors)
    {
        if (node.TryGetProperty("$ref", out var reference))
        {
            var target = reference.GetString()!;
            if (!target.StartsWith(DefinitionPrefix, StringComparison.Ordinal))
            {
                throw new InvalidDataException($"{path}: unsupported schema reference '{target}'.");
            }

            Check(_schema.GetProperty("$defs").GetProperty(target[DefinitionPrefix.Length..]), value, path, errors);
        }

        if (node.TryGetProperty("anyOf", out var choices))
        {
            CheckAlternatives(choices, value, path, errors);
        }

        if (node.TryGetProperty("type", out var type) && !MatchesType(type, value))
        {
            errors.Add($"{path}: is {value.ValueKind}, not {type.GetRawText()}");
            return;
        }

        CheckScalar(node, value, path, errors);
        if (value.ValueKind == JsonValueKind.Object)
        {
            CheckObject(node, value, path, errors);
        }

        if (value.ValueKind == JsonValueKind.Array && node.TryGetProperty("items", out var items))
        {
            var index = 0;
            foreach (var item in value.EnumerateArray())
            {
                Check(items, item, $"{path}[{index++}]", errors);
            }
        }
    }

    void CheckAlternatives(JsonElement choices, JsonElement value, string path, List<string> errors)
    {
        var alternatives = new List<string>();
        foreach (var choice in choices.EnumerateArray())
        {
            var failures = Errors(choice, value, path);
            if (failures.Count == 0)
            {
                return;
            }

            alternatives.AddRange(failures);
        }

        errors.Add($"{path}: matches no alternative");
        errors.AddRange(alternatives);
    }

    void CheckObject(JsonElement node, JsonElement value, string path, List<string> errors)
    {
        var properties = node.TryGetProperty("properties", out var declared) ? declared : default;
        foreach (var member in value.EnumerateObject())
        {
            var memberPath = $"{path}.{member.Name}";
            if (properties.ValueKind != JsonValueKind.Undefined && properties.TryGetProperty(member.Name, out var field))
            {
                Check(field, member.Value, memberPath, errors);
            }
            else if (node.TryGetProperty("additionalProperties", out var additional) && !additional.GetBoolean())
            {
                errors.Add($"{memberPath}: additional member");
            }
        }

        if (node.TryGetProperty("required", out var required))
        {
            foreach (var name in required.EnumerateArray().Select(member => member.GetString()!).Where(name => !value.TryGetProperty(name, out _)))
            {
                errors.Add($"{path}.{name}: missing required member");
            }
        }
    }
}
