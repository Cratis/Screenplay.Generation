// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;

namespace Cratis.Screenplay.Generation.DotNet;

sealed class DotNetEnumFieldReferences(DotNetAnalysisContext context)
{
    readonly ILookup<SubjectId, SourceType> _sourceTypes = context.Projects
        .SelectMany(project => new DotNetArtifactCatalog(project.Compilation).Types
            .Select(type => new SourceType(project, type, project.SubjectForType(type))))
        .ToLookup(type => type.Subject);

    public IReadOnlySet<SubjectId> ReferencedSubjects(IReadOnlyList<GenerationFact> facts) => facts
        .OfType<ArtifactFact>()
        .SelectMany(artifact => FieldsOf(artifact).Select(field => SourceReference(field)?.Subject ?? field.Property.Type.Subject))
        .Concat(facts.OfType<ArtifactMemberTypeUseFact>()
            .Where(DotNetMemberTypeUses.NamesElementType)
            .Select(fact => fact.Definition.Type.ObservedTypeSubject))
        .OfType<SubjectId>()
        .ToHashSet();

    public IEnumerable<DotNetEnumNomination> NominationsFor(IReadOnlySet<SubjectId> subjects, AdapterIdentity adapter) =>
        EnumsIn(subjects).Select(candidate => DotNetEnumNomination.From(candidate, adapter)).OfType<DotNetEnumNomination>();

    public AdapterContribution Bind(AdapterContribution contribution)
    {
        var concepts = DotNetEnumNameConflicts.ConceptsIn(contribution.Facts).Select(concept => concept.Subject).ToHashSet();
        if (concepts.Count == 0)
        {
            return contribution;
        }

        return contribution with
        {
            Facts = [.. contribution.Facts.Select(fact => fact is ArtifactFact artifact ? BindArtifact(artifact, concepts) : fact)]
        };
    }

    static IEnumerable<IPropertySymbol> PropertiesOf(INamedTypeSymbol type)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            foreach (var property in DotNetTypeShapes.PublicReadablePropertiesOf(current))
            {
                yield return property;
            }
        }
    }

    IEnumerable<SourceType> EnumsIn(IReadOnlySet<SubjectId> subjects) => _sourceTypes
        .Where(group => subjects.Contains(group.Key))
        .SelectMany(group => group)
        .Where(type => type.Symbol.TypeKind == TypeKind.Enum && context.SubjectForType(type.Symbol) == type.Subject)
        .OrderBy(type => type.Subject.Value, StringComparer.Ordinal);

    ArtifactFact BindArtifact(ArtifactFact artifact, HashSet<SubjectId> concepts) => artifact with
    {
        Definition = artifact.Definition with
        {
            Properties = [.. FieldsOf(artifact).Select(field => SourceReference(field) is { Subject: { } subject } type && concepts.Contains(subject)
                ? field.Property with { Type = type }
                : field.Property)]
        }
    };

    TypeReferenceDefinition? SourceReference(Field field)
    {
        if (field.Symbol is null)
        {
            return null;
        }

        var reference = DotNetTypeShapes.TypeReferenceFor(field.Symbol.Type, context);
        return field.Property.Type.Subject is null || field.Property.Type.Subject == reference.Subject ? reference : null;
    }

    IEnumerable<Field> FieldsOf(ArtifactFact artifact)
    {
        var owner = _sourceTypes[artifact.Subject].Take(2).ToArray();
        var properties = owner.Length == 1
            ? PropertiesOf(owner[0].Symbol)
                .GroupBy(property => DotNetTypeShapes.PropertyName(property.Name), StringComparer.Ordinal)
                .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal)
            : [];

        return artifact.Definition.Properties.Select(property => new Field(property, properties.GetValueOrDefault(property.Name)));
    }

    internal sealed record SourceType(DotNetProjectCompilation Project, INamedTypeSymbol Symbol, SubjectId Subject);

    sealed record Field(PropertyDefinition Property, IPropertySymbol? Symbol);
}
