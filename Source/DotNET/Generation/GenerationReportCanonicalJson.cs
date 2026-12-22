// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Cratis.Screenplay.Generation;

static class GenerationReportCanonicalJson
{
    public static Value Object(params (string Name, Value? Value)[] members) => new ObjectValue(members);

    public static Value Array<T>(IEnumerable<T> values, Func<T, Value> map) => new ArrayValue(values.Select(map));

    public static Value StringLiteral(string value) => new TextValue(value);

    public static Value Integer(int value) => new IntegerValue(value);

    public static Value Boolean(bool value) => new BooleanValue(value);

    public static Value EnumValue<T>(T value)
        where T : struct, Enum => StringLiteral(CamelCase(value));

    public static string CamelCase<T>(T value)
        where T : struct, Enum => JsonNamingPolicy.CamelCase.ConvertName(value.ToString());

    public static Value MeaningValue(GenerationReportValue value) => value switch
    {
        GenerationReportObjectValue item => Object([.. item.Members.Select(member => (member.Key, (Value?)MeaningValue(member.Value)))]),
        GenerationReportArrayValue array => Array(array.Items, MeaningValue),
        GenerationReportTextValue text => StringLiteral(text.Value),
        GenerationReportIntegerValue integer => Integer(integer.Value),
        GenerationReportBooleanValue boolean => Boolean(boolean.Value),
        _ => throw new InvalidOperationException("Unclassified generation report meaning value.")
    };

    public static byte[] Encode(Value value, string prefix = "")
    {
        var output = new StringBuilder(prefix);
        value.Write(output);
        return Encoding.UTF8.GetBytes(output.ToString());
    }

    static void WriteString(StringBuilder output, string value)
    {
        output.Append('"');
        foreach (var character in value)
        {
            if (character < ' ')
            {
                WriteControlCharacter(output, character);
                continue;
            }

            if (character is '"' or '\\')
            {
                output.Append('\\');
            }

            output.Append(character);
        }

        output.Append('"');
    }

    static void WriteControlCharacter(StringBuilder output, char character)
    {
        var escape = character switch
        {
            '\b' => "\\b",
            '\t' => "\\t",
            '\n' => "\\n",
            '\f' => "\\f",
            '\r' => "\\r",
            _ => "\\u00" + ((int)character).ToString("x2", CultureInfo.InvariantCulture)
        };
        output.Append(escape);
    }

    public abstract record Value
    {
        public abstract void Write(StringBuilder output);
    }

    sealed record ObjectValue((string Name, Value? Value)[] Members) : Value
    {
        public override void Write(StringBuilder output)
        {
            output.Append('{');
            var first = true;
            foreach (var (name, value) in Members.Where(member => member.Value is not null).OrderBy(member => member.Name, StringComparer.Ordinal))
            {
                if (!first)
                {
                    output.Append(',');
                }

                WriteString(output, name);
                output.Append(':');
                value!.Write(output);
                first = false;
            }

            output.Append('}');
        }
    }

    sealed record ArrayValue(IEnumerable<Value> Items) : Value
    {
        public override void Write(StringBuilder output)
        {
            output.Append('[');
            var first = true;
            foreach (var item in Items)
            {
                if (!first)
                {
                    output.Append(',');
                }

                item.Write(output);
                first = false;
            }

            output.Append(']');
        }
    }

    sealed record TextValue(string Text) : Value
    {
        public override void Write(StringBuilder output) => WriteString(output, Text);
    }

    sealed record IntegerValue(int Number) : Value
    {
        public override void Write(StringBuilder output) => output.Append(Number.ToString(CultureInfo.InvariantCulture));
    }

    sealed record BooleanValue(bool Flag) : Value
    {
        public override void Write(StringBuilder output) => output.Append(Flag ? "true" : "false");
    }
}
