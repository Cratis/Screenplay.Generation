// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;

namespace Cratis.Screenplay.Generation;

/// <summary>
/// Decides whether a specification event source can be represented exactly and bound by Screenplay.
/// </summary>
/// <param name="artifacts">The resolved artifacts keyed by their structural key.</param>
/// <param name="relationships">The resolved relationships.</param>
/// <param name="concepts">The resolved concept representations.</param>
internal sealed class SpecificationEventSourceBinding(
    IReadOnlyDictionary<string, ResolvedArtifact> artifacts,
    IReadOnlyList<ResolvedRelationship> relationships,
    IReadOnlyList<ResolvedConceptRepresentation> concepts)
{
    /// <summary>
    /// Parses a number into the double Screenplay reads and reprints, when that is exactly the written number.
    /// </summary>
    /// <param name="scalar">The invariant number text.</param>
    /// <param name="number">The number as Screenplay represents it.</param>
    /// <returns>True when the number round-trips exactly.</returns>
    public static bool TryParseNumber(string? scalar, out double number)
    {
        number = 0;
        if (!decimal.TryParse(scalar, NumberStyles.Number, CultureInfo.InvariantCulture, out var written) ||
            !double.TryParse(scalar, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed) ||
            (parsed == 0 && double.IsNegative(parsed)))
        {
            return false;
        }

        var printed = parsed.ToString("R", CultureInfo.InvariantCulture);
        if (!decimal.TryParse(printed, NumberStyles.Number, CultureInfo.InvariantCulture, out var reprinted) || reprinted != written)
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
        SpecificationValueKind.Text => source.Scalar is not null,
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

    static bool Accepts(GenerationPrimitiveKind primitive, SpecificationEventSource source) => primitive switch
    {
        GenerationPrimitiveKind.Text => source.Kind == SpecificationValueKind.Text,
        GenerationPrimitiveKind.Uuid => source.Kind == SpecificationValueKind.Text && Guid.TryParse(source.Scalar, out _),
        GenerationPrimitiveKind.Boolean => source.Kind == SpecificationValueKind.Boolean,
        GenerationPrimitiveKind.Number => source.Kind == SpecificationValueKind.Number,
        GenerationPrimitiveKind.WholeNumber => source.Kind == SpecificationValueKind.Number &&
            TryParseNumber(source.Scalar, out var number) &&
            number == Math.Truncate(number) &&
            Math.Abs(number) <= int.MaxValue,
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

    bool Accepts(TypeReferenceDefinition type, SpecificationEventSource source) =>
        Primitive(type) is { } primitive && Accepts(primitive, source);

    GenerationPrimitiveKind? Primitive(TypeReferenceDefinition type)
    {
        if (type.Subject is not { } subject)
        {
            return PrimitiveByName(type.Name);
        }

        var representation = concepts.FirstOrDefault(_ => _.Concept == subject);
        return representation is { IsConflicted: false } &&
            representation.Variants.Single().Definition is { Kind: ConceptRepresentationKind.Primitive, Primitive: { } primitive, EnumerationValues.Count: 0 }
            ? primitive
            : null;
    }

    TypeReferenceDefinition?[] CommandTypes(ArtifactKey command) => [IdentifierType(command.Subject, command.Scope)];

    TypeReferenceDefinition?[] ProducerTypes(ArtifactKey eventKey)
    {
        var producers = relationships
            .Where(_ => _.Key.Kind == RelationshipKind.Produces &&
                _.Key.Target == eventKey.Subject &&
                _.Key.TargetScope == eventKey.Scope)
            .ToArray();
        return producers.Length == 0 || producers.Any(_ => _.IsConflicted || _.Key.Discriminator == "imperative")
            ? []
            : [.. producers.Select(_ => IdentifierType(_.Key.Source, _.Key.SourceScope)).Distinct()];
    }

    TypeReferenceDefinition? IdentifierType(SubjectId subject, BackendScopeKey? scope)
    {
        var key = new ArtifactKey { Subject = subject, Kind = ArtifactKind.Command, Scope = scope };
        if (!artifacts.TryGetValue(Structural.ArtifactKey(key), out var artifact) || artifact.IsConflicted)
        {
            return null;
        }

        var identifiers = artifact.Variants.Single().Definition.Properties.Where(_ => _.IsIdentifier).ToArray();
        return identifiers is [{ Type: { IsCollection: false, IsOptional: false } type }] ? type : null;
    }
}
