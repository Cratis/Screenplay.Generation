// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using static Cratis.Screenplay.Generation.GenerationReportCanonicalJson;

namespace Cratis.Screenplay.Generation;

internal static partial class GenerationReportMeaningSchema
{
    static readonly ScalarShape _name = new(TextKind.Normalized);
    static readonly ScalarShape _authored = new(TextKind.Authored);
    static readonly Shape _flag = new BooleanShape(TrueOnly: true);
    static readonly Shape _integer = new IntegerShape();
    static readonly ArrayShape _properties = Ordered(ShapeOf(Required("name", _name), Required("type", _name), Optional("collection", _flag), Optional("optional", _flag), Optional("identifier", _flag)));
    static readonly ObjectShape _typeUse = ShapeOf(Required("type", _name), Optional("collection", _flag), Optional("optional", _flag));
    static readonly ObjectShape _parameter = ShapeOf(Required("name", _name), Required("type", _name), Optional("collection", _flag), Optional("optional", _flag));
    static readonly ArrayShape _validations = Set(ShapeOf(Required("property", _name), Required("predicate", _authored), Optional("message", _authored)), "property", "predicate", "message");
    static readonly ArrayShape _events = Set(ShapeOf(Required("event", _name)), "event");
    static readonly Shape _literal = new LiteralShape();
    static readonly ArrayShape _mappings = Ordered(ShapeOf(Required("name", _name), Required("value", _literal)));
    static readonly ArrayShape _steps = Ordered(ShapeOf(
        Required("phase", _name),
        Required("kind", _name),
        Optional("artifact", _name),
        Optional("eventSource", _literal),
        Optional("values", _mappings),
        Optional("arguments", _mappings),
        Optional("results", Ordered(ShapeOf(Required("values", _mappings)))),
        Optional("error", _authored)));

    static readonly ImmutableDictionary<string, DeclarationShape> _declarations = new Dictionary<string, DeclarationShape>(StringComparer.Ordinal)
    {
        ["concept"] = new(false, ShapeOf(
            Required("type", _name),
            Optional("values", new ArrayShape(ShapeOf(Required("name", _name), Optional("number", _integer)), [], Identity: "name")),
            Required("attributes", new ArrayShape(ShapeOf(Required("name", _name), Optional("reason", _authored)), ["name"], Identity: "name")),
            Required("validations", _validations))),
        ["type"] = new(false, ShapeOf(Required("properties", _properties))),
        ["event"] = new(true, ShapeOf(Required("properties", _properties))),
        ["readModel"] = new(true, ShapeOf(Required("properties", _properties))),
        ["command"] = new(true, ShapeOf(
            Required("properties", _properties),
            Required("validations", _validations),
            Required("produces", _events),
            Required("reads", Set(ShapeOf(Required("readModel", _name), Optional("sourceMember", _name)), "readModel", "sourceMember")))),
        ["query"] = new(true, ShapeOf(Required("returns", _typeUse), Optional("by", _parameter), Required("parameters", Ordered(_parameter)))),
        ["reducer"] = new(true, ShapeOf(Required("readModel", _name), Required("rules", _events))),
        ["specification"] = new(true, ShapeOf(Required("steps", _steps)))
    }.ToImmutableDictionary(StringComparer.Ordinal);

    static readonly Comparer<byte[]> _bytes = Comparer<byte[]>.Create((left, right) => left.AsSpan().SequenceCompareTo(right));

    enum TextKind
    {
        Normalized,
        Authored
    }

    public static bool IsIdentifier(string segment, string kind) =>
        AdapterContributionText.IsNormalized(segment, allowWhitespace: false) &&
        (kind == "concept" ? ConceptIdentifier() : Identifier()).IsMatch(segment);

    public static ImmutableArray<GenerationReportMeaning> Canonicalize(ImmutableArray<GenerationReportMeaning> entries) =>
        [.. entries.OrderBy(entry => entry.Id, StringComparer.Ordinal).Select(entry => entry with
        {
            Definition = (GenerationReportObjectValue)_declarations[entry.Kind].Definition.Canonicalize(entry.Definition)
        })];

    public static string ContentDigest(GenerationReportMeaning entry) => Convert.ToHexStringLower(SHA256.HashData(
        Encode(GenerationReportDocumentMapping.MeaningContent(Canonicalize([entry])[0]))));

    public static void Validate(GenerationReport report, Action<string, string> refuse)
    {
        if (report.Fingerprints.Semantic is null && !report.Meaning.IsEmpty)
        {
            refuse(GenerationDiagnosticCodes.UnclassifiedReportValue, "fingerprints.semantic");
        }

        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var entry in report.Meaning)
        {
            if (!ids.Add(entry.Id))
            {
                refuse(GenerationDiagnosticCodes.DuplicateReportIdentity, "meaning.id");
            }

            Validate(entry, refuse);
        }
    }

    [GeneratedRegex(@"\A[A-Za-z_]\w*\z", RegexOptions.NonBacktracking)]
    private static partial Regex Identifier();

    [GeneratedRegex(@"\A\w+\z", RegexOptions.NonBacktracking)]
    private static partial Regex ConceptIdentifier();

    static void Validate(GenerationReportMeaning entry, Action<string, string> refuse)
    {
        if (entry.Kind is null || !_declarations.TryGetValue(entry.Kind, out var declaration))
        {
            refuse(GenerationDiagnosticCodes.UnclassifiedReportValue, "meaning.kind");
            return;
        }

        var valid = true;
        void Refuse(string code, string path)
        {
            valid = false;
            refuse(code, path);
        }

        ValidateScope(entry, declaration.SliceOwned, Refuse);
        declaration.Definition.Validate(entry.Definition, "meaning.definition", Refuse);
        if (entry.Kind == "concept")
        {
            ValidateConceptValues(entry.Definition, Refuse);
        }

        // Content can only be canonicalized once its shape is known to be valid.
        if (valid && !HasMatchingDigest(entry))
        {
            refuse(GenerationDiagnosticCodes.UnsafeReportValue, "meaning.id");
        }
    }

    static bool HasMatchingDigest(GenerationReportMeaning entry)
    {
        var suffix = entry.Id.IndexOf('~');
        return suffix < 0 || string.Equals(entry.Id[(suffix + 1)..], ContentDigest(entry), StringComparison.Ordinal);
    }

    static void ValidateScope(GenerationReportMeaning entry, bool sliceOwned, Action<string, string> refuse)
    {
        if (!HasValidId(entry, sliceOwned))
        {
            refuse(GenerationDiagnosticCodes.UnsafeReportValue, "meaning.id");
        }

        if (sliceOwned != (entry.SliceKind is not null))
        {
            refuse(GenerationDiagnosticCodes.UnclassifiedReportValue, "meaning.sliceKind");
        }
        else if (entry.SliceKind is { } sliceKind && !AdapterContributionText.IsNormalized(sliceKind, allowWhitespace: false))
        {
            refuse(GenerationDiagnosticCodes.UnsafeReportValue, "meaning.sliceKind");
        }
    }

    static bool HasValidId(GenerationReportMeaning entry, bool sliceOwned)
    {
        var prefix = entry.Kind + ":";
        if (entry.Id?.StartsWith(prefix, StringComparison.Ordinal) is not true)
        {
            return false;
        }

        var name = entry.Id[prefix.Length..];
        var suffix = name.IndexOf('~');
        if (suffix >= 0)
        {
            name = name[..suffix];
        }

        var segments = name.Split('.');
        return (sliceOwned ? segments.Length >= 4 : segments.Length == 1) && segments.All(segment => IsIdentifier(segment, entry.Kind));
    }

    static void ValidateConceptValues(GenerationReportObjectValue definition, Action<string, string> refuse)
    {
        if (definition?.Members is { } members && members.ContainsKey("values") != (TextMember(definition, "type") == "Enum"))
        {
            refuse(GenerationDiagnosticCodes.UnclassifiedReportValue, "meaning.definition.values");
        }
    }

    static string? TextMember(GenerationReportValue value, string name) =>
        value is GenerationReportObjectValue item && item.Members?.TryGetValue(name, out var member) is true && member is GenerationReportTextValue text ? text.Value : null;

    static ObjectShape ShapeOf(params Member[] members) => new(members.ToImmutableDictionary(member => member.Name, StringComparer.Ordinal));

    static ArrayShape Ordered(Shape item) => new(item, []);

    static ArrayShape Set(Shape item, params string[] keys) => new(item, [.. keys]);

    static Member Required(string name, Shape shape) => new(name, shape, true);

    static Member Optional(string name, Shape shape) => new(name, shape, false);

    static bool IsWellFormed(string value)
    {
        for (var index = 0; index < value.Length; index++)
        {
            if (!char.IsSurrogate(value[index]))
            {
                continue;
            }

            if (!char.IsSurrogatePair(value, index))
            {
                return false;
            }

            index++;
        }

        return true;
    }

    sealed record DeclarationShape(bool SliceOwned, ObjectShape Definition);

    sealed record Member(string Name, Shape Shape, bool IsRequired);

    abstract record Shape
    {
        public abstract void Validate(GenerationReportValue? value, string path, Action<string, string> refuse);

        public virtual GenerationReportValue Canonicalize(GenerationReportValue value) => value;

        protected static void Unclassified(string path, Action<string, string> refuse) => refuse(GenerationDiagnosticCodes.UnclassifiedReportValue, path);
    }

    sealed record ScalarShape(TextKind Kind) : Shape
    {
        public override void Validate(GenerationReportValue? value, string path, Action<string, string> refuse)
        {
            if (value is not GenerationReportTextValue text)
            {
                Unclassified(path, refuse);
            }
            else if (text.Value is null || !IsWellFormed(text.Value) ||
                (Kind == TextKind.Normalized && !AdapterContributionText.IsNormalized(text.Value, allowWhitespace: false)))
            {
                refuse(GenerationDiagnosticCodes.UnsafeReportValue, path);
            }
        }
    }

    sealed record BooleanShape(bool TrueOnly) : Shape
    {
        public override void Validate(GenerationReportValue? value, string path, Action<string, string> refuse)
        {
            if (value is not GenerationReportBooleanValue boolean || (TrueOnly && !boolean.Value))
            {
                Unclassified(path, refuse);
            }
        }
    }

    sealed record IntegerShape : Shape
    {
        public override void Validate(GenerationReportValue? value, string path, Action<string, string> refuse)
        {
            if (value is not GenerationReportIntegerValue)
            {
                Unclassified(path, refuse);
            }
        }
    }

    sealed record ObjectShape(ImmutableDictionary<string, Member> Members) : Shape
    {
        public override void Validate(GenerationReportValue? value, string path, Action<string, string> refuse)
        {
            if (value is not GenerationReportObjectValue item || item.Members is null)
            {
                Unclassified(path, refuse);
                return;
            }

            // Do not let a caller-supplied dictionary comparer change the wire member names.
            var supplied = item.Members.Keys.ToHashSet(StringComparer.Ordinal);
            if (Members.Values.Any(member => member.IsRequired && !supplied.Contains(member.Name)))
            {
                Unclassified(path, refuse);
            }

            foreach (var (name, memberValue) in item.Members)
            {
                if (Members.TryGetValue(name, out var member))
                {
                    member.Shape.Validate(memberValue, $"{path}.{name}", refuse);
                }
                else
                {
                    Unclassified(path, refuse);
                }
            }
        }

        public override GenerationReportValue Canonicalize(GenerationReportValue value) => new GenerationReportObjectValue
        {
            Members = ((GenerationReportObjectValue)value).Members.ToImmutableSortedDictionary(
                member => member.Key, member => Members[member.Key].Shape.Canonicalize(member.Value), StringComparer.Ordinal)
        };
    }

    sealed record ArrayShape(Shape Item, ImmutableArray<string> Keys, string? Identity = null) : Shape
    {
        public override void Validate(GenerationReportValue? value, string path, Action<string, string> refuse)
        {
            if (value is not GenerationReportArrayValue array || array.Items.IsDefault)
            {
                Unclassified(path, refuse);
                return;
            }

            var valid = true;
            foreach (var item in array.Items)
            {
                Item.Validate(item, path, (code, member) =>
                {
                    valid = false;
                    refuse(code, member);
                });
            }

            if (valid && Identity is not null && HasDuplicateIdentities(array.Items, Identity))
            {
                refuse(GenerationDiagnosticCodes.DuplicateReportIdentity, $"{path}.{Identity}");
            }
        }

        public override GenerationReportValue Canonicalize(GenerationReportValue value)
        {
            var items = ((GenerationReportArrayValue)value).Items.Select(Item.Canonicalize);
            if (Keys.IsEmpty)
            {
                return new GenerationReportArrayValue { Items = [.. items] };
            }

            var ordered = items.Select(item => (Item: item, Bytes: Encoded(item))).OrderBy(entry => TextMember(entry.Item, Keys[0]), StringComparer.Ordinal);
            foreach (var key in Keys.Skip(1))
            {
                ordered = ordered.ThenBy(entry => TextMember(entry.Item, key), StringComparer.Ordinal);
            }

            var distinct = ImmutableArray.CreateBuilder<GenerationReportValue>();
            byte[]? previous = null;
            foreach (var (item, bytes) in ordered.ThenBy(entry => entry.Bytes, _bytes))
            {
                if (previous is null || !bytes.AsSpan().SequenceEqual(previous))
                {
                    distinct.Add(item);
                    previous = bytes;
                }
            }

            return new GenerationReportArrayValue { Items = distinct.ToImmutable() };
        }

        bool HasDuplicateIdentities(ImmutableArray<GenerationReportValue> items, string name) => items
            .GroupBy(item => TextMember(item, name), StringComparer.Ordinal)
            .Any(group => Keys.IsEmpty ? group.Skip(1).Any() : HasDifferentContent(group));

        static bool HasDifferentContent(IEnumerable<GenerationReportValue> group)
        {
            var first = Encoded(group.First());
            return group.Skip(1).Any(item => !Encoded(item).AsSpan().SequenceEqual(first));
        }

        static byte[] Encoded(GenerationReportValue value) => Encode(MeaningValue(value));
    }

    sealed record LiteralShape : Shape
    {
        static readonly ObjectShape _nullLiteral = ShapeOf(Required("kind", _name));
        static readonly ObjectShape _textLiteral = ShapeOf(Required("kind", _name), Required("value", _authored));
        static readonly ObjectShape _booleanLiteral = ShapeOf(Required("kind", _name), Required("value", new BooleanShape(TrueOnly: false)));

        public override void Validate(GenerationReportValue? value, string path, Action<string, string> refuse)
        {
            var shape = value is null ? null : TextMember(value, "kind") switch
            {
                "null" => _nullLiteral,
                "text" or "number" => _textLiteral,
                "boolean" => _booleanLiteral,
                _ => null
            };
            if (shape is null)
            {
                Unclassified(path, refuse);
            }
            else
            {
                shape.Validate(value, path, refuse);
            }
        }
    }
}
