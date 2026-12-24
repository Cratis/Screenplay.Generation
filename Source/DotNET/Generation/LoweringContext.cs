// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Screenplay.Diagnostics;
using Cratis.Screenplay.Syntax;
using Cratis.Screenplay.Syntax.Specifications;

namespace Cratis.Screenplay.Generation;

/// <summary>
/// Represents an artifact together with the placement and source it was lowered from.
/// </summary>
/// <param name="Definition">The artifact definition.</param>
/// <param name="Placement">The effective placement of the artifact.</param>
/// <param name="Source">The first source location of the placement evidence.</param>
internal sealed record PlacedArtifact(
    ArtifactDefinition Definition,
    ArtifactPlacement Placement,
    SourceRange? Source);

/// <summary>
/// Provides the resolved relationships, artifact, concept and composite type names the lowering steps share.
/// </summary>
/// <param name="graph">The resolved application graph.</param>
/// <param name="conceptNames">The emitted concept names by source subject.</param>
/// <param name="compositeNames">The emitted composite names by source subject.</param>
/// <param name="sink">The sink collecting diagnostics and coverage.</param>
internal sealed class LoweringContext(
    ResolvedApplicationGraph graph,
    IReadOnlyDictionary<string, string> conceptNames,
    IReadOnlyDictionary<string, string> compositeNames,
    LoweringSink sink)
{
    readonly IReadOnlyList<RelationshipDefinition> _relationships =
    [
        .. graph.Relationships
            .Where(_ => !_.IsConflicted &&
                        _.Key.Kind != RelationshipKind.Unknown &&
                        Enum.IsDefined(_.Key.Kind))
            .Select(_ => _.Definitions.Single())
    ];
    readonly IReadOnlyList<ArtifactDefinition> _artifacts =
    [
        .. graph.Artifacts
            .Where(_ => !_.IsConflicted)
            .Select(_ => _.Variants.Single().Definition)
    ];

    readonly IReadOnlyDictionary<string, ResolvedProductionMapping> _productionMappings =
        graph.ProductionMappings.ToDictionary(_ => Structural.RelationshipKey(_.Production), StringComparer.Ordinal);

    public LoweringSink Sink { get; } = sink;

    public static SubjectId? CompositeSubject(TypeReferenceDefinition type) =>
        type.Scope is null && type.TargetArtifactKind is null or ArtifactKind.CompositeType ? type.Subject : null;

    public RelationshipDefinition[] RelationshipsFrom(ArtifactKey source, RelationshipKind kind) =>
    [
        .. _relationships
            .Where(_ => _.Key.Source == source.Subject && _.Key.SourceScope == source.Scope && _.Key.Kind == kind)
            .OrderBy(Canonical.Relationship, StringComparer.Ordinal)
    ];

    public ArtifactDefinition? Artifact(SubjectId subject, ArtifactKind kind, BackendScopeKey? scope = null) =>
        _artifacts.FirstOrDefault(_ => _.Key.Subject == subject && _.Key.Kind == kind && _.Key.Scope == scope);

    public string? ArtifactName(SubjectId subject, ArtifactKind kind, BackendScopeKey? scope = null) =>
        Artifact(subject, kind, scope)?.Name;

    public ResolvedProductionMapping? ProductionMappingFor(RelationshipKey production) =>
        _productionMappings.GetValueOrDefault(Structural.RelationshipKey(production));

    public string TypeName(TypeReferenceDefinition type) => ConceptTypeName(type) ?? CompositeTypeName(type) ?? type.Name;

    /// <summary>Gets the artifact the printed type name refers to, or null when the name is only the observed fallback.</summary>
    /// <param name="type">The type reference.</param>
    /// <returns>The emitted concept or composite, if any.</returns>
    public ArtifactKey? TypeTarget(TypeReferenceDefinition type)
    {
        if (ConceptTypeName(type) is not null)
        {
            return new() { Subject = type.Subject!, Kind = ArtifactKind.Concept };
        }

        return CompositeTypeName(type) is not null
            ? new() { Subject = type.Subject!, Kind = ArtifactKind.CompositeType }
            : null;
    }

    public string TypeNameWithoutComposite(TypeReferenceDefinition type) => ConceptTypeName(type) ?? type.Name;

    public ValidateSyntax[] ValidationsFor(ArtifactDefinition command) => ValidatorLowering.BuildValidations(graph, command, Sink);

    public SpecificationSyntax[] SpecificationsFor(ArtifactPlacement placement) =>
        SpecificationSyntaxLowerer.Lower(
            graph,
            placement,
            artifact => ArtifactName(artifact.Subject, artifact.Kind, artifact.Scope),
            Sink);

    string? CompositeTypeName(TypeReferenceDefinition type) =>
        CompositeSubject(type) is { } subject && compositeNames.TryGetValue(subject.Value, out var compositeName)
            ? compositeName
            : null;

    string? ConceptTypeName(TypeReferenceDefinition type) =>
        type.Subject is { } subject && type.Scope is null && type.TargetArtifactKind is null or ArtifactKind.Concept &&
        conceptNames.TryGetValue(subject.Value, out var conceptName)
            ? conceptName
            : null;
}
