// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Cratis.Screenplay.Generation.for_GenerationReport.given;

static class rfc8785_canonicalizer
{
    static readonly UTF8Encoding _utf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    public static byte[] Encode(JsonElement value)
    {
        var output = new StringBuilder();
        Append(value, output);
        return _utf8.GetBytes(output.ToString());
    }

    static void Append(JsonElement value, StringBuilder output)
    {
        switch (value.ValueKind)
        {
            case JsonValueKind.Object:
                Object(value, output);
                break;
            case JsonValueKind.Array:
                Array(value, output);
                break;
            case JsonValueKind.String:
                String(value.GetString()!, output);
                break;
            case JsonValueKind.Number when value.TryGetInt64(out var integer) && integer is >= -9007199254740991 and <= 9007199254740991:
                output.Append(integer.ToString(CultureInfo.InvariantCulture));
                break;
            case JsonValueKind.True:
                output.Append("true");
                break;
            case JsonValueKind.False:
                output.Append("false");
                break;
            case JsonValueKind.Null:
                output.Append("null");
                break;
            default:
                throw new InvalidDataException($"Unsupported RFC 8785 vector value: {value.ValueKind}. Only safe integers are supported.");
        }
    }

    static void Object(JsonElement value, StringBuilder output)
    {
        output.Append('{');
        var first = true;
        foreach (var member in value.EnumerateObject().OrderBy(member => member.Name, StringComparer.Ordinal))
        {
            Separator(output, ref first);
            String(member.Name, output);
            output.Append(':');
            Append(member.Value, output);
        }

        output.Append('}');
    }

    static void Array(JsonElement value, StringBuilder output)
    {
        output.Append('[');
        var first = true;
        foreach (var item in value.EnumerateArray())
        {
            Separator(output, ref first);
            Append(item, output);
        }

        output.Append(']');
    }

    static void Separator(StringBuilder output, ref bool first)
    {
        if (!first)
        {
            output.Append(',');
        }

        first = false;
    }

    static void String(string value, StringBuilder output)
    {
        output.Append('"');
        foreach (var character in value)
        {
            switch (character)
            {
                case '"': output.Append("\\\""); break;
                case '\\': output.Append("\\\\"); break;
                case '\b': output.Append("\\b"); break;
                case '\t': output.Append("\\t"); break;
                case '\n': output.Append("\\n"); break;
                case '\f': output.Append("\\f"); break;
                case '\r': output.Append("\\r"); break;
                case < ' ': output.Append("\\u").Append(((int)character).ToString("x4", CultureInfo.InvariantCulture)); break;
                default: output.Append(character); break;
            }
        }

        output.Append('"');
    }
}
