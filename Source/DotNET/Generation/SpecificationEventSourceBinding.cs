// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text;
using System.Text.RegularExpressions;

namespace Cratis.Screenplay.Generation;

/// <summary>
/// Decides whether a specification event source can be represented exactly and bound by Screenplay.
/// </summary>
/// <param name="emittedCommands">The commands lowering emits, keyed by their structural key.</param>
/// <param name="relationships">The resolved relationships.</param>
/// <param name="emittedConcepts">The representations of the concepts lowering emits, keyed by concept subject.</param>
internal sealed partial class SpecificationEventSourceBinding(
    IReadOnlyDictionary<string, ArtifactDefinition> emittedCommands,
    IReadOnlyList<ResolvedRelationship> relationships,
    IReadOnlyDictionary<string, ConceptRepresentationDefinition> emittedConcepts)
{
    /// <summary>
    /// Gets the Screenplay literal value of a validated event source.
    /// </summary>
    /// <param name="source">The event source.</param>
    /// <returns>The literal value.</returns>
    public static object? LiteralValue(SpecificationEventSource source) => source.Kind switch
    {
        SpecificationValueKind.Number => SpecificationNumber.TryParse(source.Scalar, out var number) ? number : null,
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
        SpecificationValueKind.Number => SpecificationNumber.TryParse(source.Scalar, out _),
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

    [GeneratedRegex("^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$", RegexOptions.CultureInvariant, 1000)]
    private static partial Regex CanonicalUuid();

    static bool Accepts(GenerationPrimitiveKind primitive, SpecificationEventSource source) => primitive switch
    {
        GenerationPrimitiveKind.Text => source.Kind == SpecificationValueKind.Text,
        GenerationPrimitiveKind.Uuid => source.Kind == SpecificationValueKind.Text && CanonicalUuid().IsMatch(source.Scalar),
        GenerationPrimitiveKind.Boolean => source.Kind == SpecificationValueKind.Boolean,
        GenerationPrimitiveKind.Number => source.Kind == SpecificationValueKind.Number,
        GenerationPrimitiveKind.WholeNumber => source.Kind == SpecificationValueKind.Number &&
            SpecificationNumber.TryParse(source.Scalar, out var number) &&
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

    static (bool Known, TypeReferenceDefinition? Type) IdentifierType(ArtifactDefinition command)
    {
        var identifiers = command.Properties.Where(_ => _.IsIdentifier).ToArray();
        return identifiers switch
        {
            [] => (true, null),
            [{ Type: { IsCollection: false, IsOptional: false } type }] => (true, type),
            _ => default
        };
    }

    bool Accepts(TypeReferenceDefinition type, SpecificationEventSource source) =>
        Primitive(type) is { } primitive && Accepts(primitive, source);

    // A bare primitive name binds as that primitive. A concept reference binds through the concept's underlying primitive,
    // but only when lowering emits the concept and prints the reference by its name (the same decision ConceptLowering
    // makes), so Screenplay resolves it. Enumeration concepts, concepts lowering omits, scoped references and other named
    // types (including bare names without a subject, which may or may not resolve to an emitted declaration) are refused.
    GenerationPrimitiveKind? Primitive(TypeReferenceDefinition type) => type switch
    {
        { Scope: not null } => null,
        { Subject: null } => PrimitiveByName(type.Name),
        { TargetArtifactKind: null or ArtifactKind.Concept, Subject: { } subject } when
            emittedConcepts.TryGetValue(subject.Value, out var representation) &&
            representation is { Kind: ConceptRepresentationKind.Primitive, Primitive: { } primitive } => primitive,
        _ => null
    };

    TypeReferenceDefinition?[] CommandTypes(ArtifactKey command) =>
        FindCommand(command.Subject, command.Scope) is { } definition &&
        IdentifierType(definition) is { Known: true, Type: { } type } ? [type] : [];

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
        foreach (var command in CommandsProducing(eventKey, produces))
        {
            if (IdentifierType(command) is not { Known: true } identifier)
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

    IEnumerable<ArtifactDefinition> CommandsProducing(ArtifactKey eventKey, ResolvedRelationship[] produces) =>
        produces.GroupBy(_ => (_.Key.Source, _.Key.SourceScope))
            .Where(source => EmittedProductions.Of(source.Select(_ => _.Definitions[0]))
                .Any(_ => _.Key.Target == eventKey.Subject && _.Key.TargetScope == eventKey.Scope))
            .Select(source => FindCommand(source.Key.Source, source.Key.SourceScope))
            .OfType<ArtifactDefinition>();

    ArtifactDefinition? FindCommand(SubjectId subject, BackendScopeKey? scope) =>
        emittedCommands.GetValueOrDefault(Structural.ArtifactKey(new() { Subject = subject, Kind = ArtifactKind.Command, Scope = scope }));
}
