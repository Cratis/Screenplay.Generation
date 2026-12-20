// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Cratis.Screenplay.Generation;

/// <summary>
/// Decides whether a specification event source can be represented exactly and bound by Screenplay.
/// </summary>
/// <param name="artifacts">The resolved artifacts keyed by their structural key.</param>
/// <param name="relationships">The resolved relationships.</param>
internal sealed partial class SpecificationEventSourceBinding(
    IReadOnlyDictionary<string, ResolvedArtifact> artifacts,
    IReadOnlyList<ResolvedRelationship> relationships)
{
    /// <summary>
    /// Parses a number into the double Screenplay reads and reprints, when that is exactly the written number.
    /// </summary>
    /// <param name="scalar">The invariant number text.</param>
    /// <param name="number">The number as Screenplay represents it.</param>
    /// <returns>True when the written number is exactly what Screenplay reprints.</returns>
    public static bool TryParseNumber(string? scalar, out double number)
    {
        number = 0;
        if (!TryNormalize(scalar, out var written, out var isZero) ||
            !double.TryParse(written, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) ||
            (isZero && scalar![0] == '-'))
        {
            return false;
        }

        if (!TryNormalize(parsed.ToString("R", CultureInfo.InvariantCulture), out var reprinted, out _) ||
            !string.Equals(written, reprinted, StringComparison.Ordinal))
        {
            return false;
        }

        number = parsed;
        return true;
    }

    /// <summary>
    /// Gets the Screenplay literal value of a validated event source.
    /// </summary>
    /// <param name="source">The event source.</param>
    /// <returns>The literal value.</returns>
    public static object? LiteralValue(SpecificationEventSource source) => source.Kind switch
    {
        SpecificationValueKind.Number => TryParseNumber(source.Scalar, out var number) ? number : null,
        SpecificationValueKind.Boolean => string.Equals(source.Scalar, "true", StringComparison.Ordinal),
        _ => source.Scalar
    };

    /// <summary>
    /// Gets whether the source is representable as a literal of its kind, independent of the artifact it belongs to.
    /// </summary>
    /// <param name="source">The event source.</param>
    /// <returns>True when the source is exactly representable.</returns>
    public static bool IsRepresentable(SpecificationEventSource source) => source.Kind switch
    {
        SpecificationValueKind.Text => source.Scalar?.Any(char.IsControl) == false && IsWellFormed(source.Scalar),
        SpecificationValueKind.Number => TryParseNumber(source.Scalar, out _),
        SpecificationValueKind.Boolean =>
            string.Equals(source.Scalar, "true", StringComparison.Ordinal) ||
            string.Equals(source.Scalar, "false", StringComparison.Ordinal),
        _ => false
    };

    /// <summary>
    /// Gets whether Screenplay can bind the source to the event source identity type of the step artifact.
    /// </summary>
    /// <param name="step">The step carrying the source.</param>
    /// <param name="source">The event source.</param>
    /// <returns>True when the identity type is known and accepts the source.</returns>
    public bool Binds(SpecificationStepDefinition step, SpecificationEventSource source)
    {
        if (step.Artifact is null)
        {
            return false;
        }

        var types = step.Kind == SpecificationStepKind.Command
            ? CommandTypes(step.Artifact)
            : ProducerTypes(step.Artifact);
        return types is [{ } type] && Accepts(type, source);
    }

    static bool IsWellFormed(string text)
    {
        try
        {
            _ = new UTF8Encoding(false, true).GetBytes(text);
            return true;
        }
        catch (EncoderFallbackException)
        {
            return false;
        }
    }

    // Lexically normalizes a plain decimal (optional sign, digits, optional fraction) by dropping a plus sign,
    // leading zeros, a trailing point and trailing fractional zeros. Anything else, such as an exponent or whitespace, is refused.
    static bool TryNormalize(string? text, out string normalized, out bool isZero)
    {
        normalized = string.Empty;
        isZero = false;
        var match = text is null ? null : NumberPattern().Match(text);
        if (match is not { Success: true })
        {
            return false;
        }

        var integer = match.Groups["integer"].Value.TrimStart('0');
        var fraction = match.Groups["fraction"].Value.TrimEnd('0');
        integer = integer.Length == 0 ? "0" : integer;
        isZero = integer == "0" && fraction.Length == 0;
        var sign = match.Groups["sign"].Value == "-" && !isZero ? "-" : string.Empty;
        normalized = fraction.Length == 0 ? $"{sign}{integer}" : $"{sign}{integer}.{fraction}";
        return true;
    }

    [GeneratedRegex(@"^(?<sign>[+-]?)(?<integer>[0-9]+)(\.(?<fraction>[0-9]*))?$", RegexOptions.CultureInvariant, 1000)]
    private static partial Regex NumberPattern();

    [GeneratedRegex("^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$", RegexOptions.CultureInvariant, 1000)]
    private static partial Regex CanonicalUuid();

    static bool Accepts(GenerationPrimitiveKind primitive, SpecificationEventSource source) => primitive switch
    {
        GenerationPrimitiveKind.Text => source.Kind == SpecificationValueKind.Text,
        GenerationPrimitiveKind.Uuid => source.Kind == SpecificationValueKind.Text && CanonicalUuid().IsMatch(source.Scalar),
        GenerationPrimitiveKind.Boolean => source.Kind == SpecificationValueKind.Boolean,
        GenerationPrimitiveKind.Number => source.Kind == SpecificationValueKind.Number,
        GenerationPrimitiveKind.WholeNumber => source.Kind == SpecificationValueKind.Number &&
            TryParseNumber(source.Scalar, out var number) &&
            number == Math.Truncate(number),
        _ => false
    };

    static GenerationPrimitiveKind? PrimitiveByName(string name) => name switch
    {
        "String" => GenerationPrimitiveKind.Text,
        "Uuid" => GenerationPrimitiveKind.Uuid,
        "Int" => GenerationPrimitiveKind.WholeNumber,
        "Decimal" => GenerationPrimitiveKind.Number,
        "Bool" => GenerationPrimitiveKind.Boolean,
        _ => null
    };

    static bool Accepts(TypeReferenceDefinition type, SpecificationEventSource source) =>
        Primitive(type) is { } primitive && Accepts(primitive, source);

    // Concepts and other named types are refused: whether one is emitted (and so printed by concept name) is decided
    // later, during lowering, and a bare name that is not emitted would not resolve in Screenplay.
    static GenerationPrimitiveKind? Primitive(TypeReferenceDefinition type) =>
        type.Subject is null && type.Scope is null ? PrimitiveByName(type.Name) : null;

    TypeReferenceDefinition?[] CommandTypes(ArtifactKey command) =>
        IdentifierType(command.Subject, command.Scope) is { Known: true, Type: { } type } ? [type] : [];

    // The identity types of the commands whose emitted productions include the event, as the binder collects them:
    // commands without an identifier add no type, and the event is typed only when the others agree on exactly one.
    TypeReferenceDefinition?[] ProducerTypes(ArtifactKey eventKey)
    {
        var produces = relationships.Where(_ => _.Key.Kind == RelationshipKind.Produces).ToArray();
        if (produces.Any(_ => _.IsConflicted))
        {
            return [];
        }

        var types = new List<TypeReferenceDefinition>();
        foreach (var source in produces.GroupBy(_ => (_.Key.Source, _.Key.SourceScope)))
        {
            var emitted = EmittedProductions.Of(source.Select(_ => _.Definitions[0]));
            if (!emitted.Any(_ => _.Key.Target == eventKey.Subject && _.Key.TargetScope == eventKey.Scope))
            {
                continue;
            }

            if (IdentifierType(source.Key.Source, source.Key.SourceScope) is not { Known: true } identifier)
            {
                return [];
            }

            if (identifier.Type is { } type)
            {
                types.Add(type);
            }
        }

        return [.. types.Distinct()];
    }

    (bool Known, TypeReferenceDefinition? Type)? IdentifierType(SubjectId subject, BackendScopeKey? scope)
    {
        var key = new ArtifactKey { Subject = subject, Kind = ArtifactKind.Command, Scope = scope };
        if (!artifacts.TryGetValue(Structural.ArtifactKey(key), out var artifact) || artifact.IsConflicted)
        {
            return null;
        }

        var identifiers = artifact.Variants.Single().Definition.Properties.Where(_ => _.IsIdentifier).ToArray();
        return identifiers switch
        {
            [] => (true, null),
            [{ Type: { IsCollection: false, IsOptional: false } type }] => (true, type),
            _ => null
        };
    }
}
