// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using Microsoft.CodeAnalysis;

namespace Cratis.Screenplay.Generation.DotNet;

/// <summary>Returns the exact observation and a separately attributable one-layer printable view.</summary>
public sealed record DotNetTypeUseCompatibilityResult
{
    /// <summary>Gets the exact type-use observation, including every source node.</summary>
    public required TypeUseDefinition Observation { get; init; }

    /// <summary>Gets the explicit version 1 compatibility projection.</summary>
    public required TypeUseCompatibilityProjectionDefinition Projection { get; init; }
}

/// <summary>Builds explicit one-layer compatibility views without changing the existing type-shape helpers.</summary>
public static class DotNetTypeUseCompatibility
{
    const int MaximumWalkDepth = 64;

    /// <summary>Observes an exact Roslyn type in one traversal and selects its one-layer printable symbol.</summary>
    /// <param name="type">The exact source type symbol.</param>
    /// <param name="context">The analyzed authored source context.</param>
    /// <param name="observationId">The identifier of the original type-use fact.</param>
    /// <returns>The lossless observation and the explicit printable projection.</returns>
    public static DotNetTypeUseCompatibilityResult Project(ITypeSymbol type, DotNetAnalysisContext context, FactId observationId) =>
        Project(type, context, observationId, null);

    /// <summary>Observes an exact type and its explicitly supplied per-symbol scopes before selecting its printable symbol.</summary>
    /// <param name="type">The exact source type symbol.</param>
    /// <param name="context">The analyzed authored source context.</param>
    /// <param name="observationId">The identifier of the original type-use fact.</param>
    /// <param name="scopeForType">Optional scope lookup for authored named types; unowned symbols never receive a scope.</param>
    /// <returns>The lossless scoped observation and the explicit printable projection.</returns>
    public static DotNetTypeUseCompatibilityResult Project(ITypeSymbol type, DotNetAnalysisContext context, FactId observationId, Func<INamedTypeSymbol, BackendScopeKey?>? scopeForType = null)
    {
        var exact = Observe(type, context, scopeForType);
        var optional = exact.Shape[0] == TypeUseShapeKind.Optional;
        var index = optional ? 1 : 0;
        var collection = exact.Shape[index] == TypeUseShapeKind.Collection;
        index += collection ? 1 : 0;
        var selected = exact.Nodes![index];
        return new()
        {
            Observation = exact,
            Projection = new()
            {
                TypeUse = observationId,
                Profile = TypeUseCompatibilityProfile.OneLayerCollection,
                Version = 1,
                SourceNodeIndex = index,
                Type = new()
                {
                    Name = selected.Name,
                    ObservedTypeSubject = selected.Subject,
                    ObservedScope = selected.Scope,
                    Shape = [.. optional ? new[] { TypeUseShapeKind.Optional } : [], .. collection ? new[] { TypeUseShapeKind.Collection } : [], TypeUseShapeKind.Named]
                }
            }
        };
    }

    /// <summary>Creates an opted-in member type use for the legacy printable view of a jagged array, only when the source symbol is an array of arrays.</summary>
    /// <param name="type">The exact source type symbol of the member.</param>
    /// <param name="context">The analyzed authored source context.</param>
    /// <param name="member">The artifact member the type use describes.</param>
    /// <param name="definition">The marked observation with the collection origins read from the symbols, when the type is an array of arrays.</param>
    /// <returns><see langword="true"/> when the member type is an array whose element is an array; otherwise, <see langword="false"/>.</returns>
    public static bool TryCreateLegacyJaggedArrayMember(ITypeSymbol type, DotNetAnalysisContext context, ArtifactMemberKey member, [NotNullWhen(true)] out ArtifactMemberTypeUseDefinition? definition)
    {
        definition = null;
        if (BoundedWalk(type) is not var (terminal, shape, origins) ||
            !LeadsWithTwoArrays(shape, origins) ||
            DotNetTypeShapes.TypeReferenceFor(type) is not { IsCollection: true, Name: "" })
        {
            return false;
        }

        definition = new()
        {
            Member = member,
            Type = new()
            {
                Name = DotNetTypeShapes.TypeName(terminal),
                ObservedTypeSubject = terminal is INamedTypeSymbol named ? context.SubjectForType(named) : null,
                Shape = shape
            },
            UseLegacyJaggedArrayReference = true,
            CollectionOrigins = origins
        };
        return true;
    }

    static bool LeadsWithTwoArrays(IReadOnlyList<TypeUseShapeKind> shape, IReadOnlyList<TypeUseCollectionOriginKind> origins) =>
        origins is [TypeUseCollectionOriginKind.Array, TypeUseCollectionOriginKind.Array, ..] &&
        shape.Where(kind => kind != TypeUseShapeKind.Optional).Take(2).All(kind => kind == TypeUseShapeKind.Collection);

    // A self-referencing type revisits a symbol and an expanding generic never does, so both a visited set and a depth bound end the walk.
    static (ITypeSymbol Terminal, IReadOnlyList<TypeUseShapeKind> Shape, IReadOnlyList<TypeUseCollectionOriginKind> Origins)? BoundedWalk(ITypeSymbol type)
    {
        List<TypeUseShapeKind> shape = [];
        List<TypeUseCollectionOriginKind> origins = [];
        var visited = new HashSet<ITypeSymbol>(SymbolEqualityComparer.IncludeNullability);
        var current = type;
        while (shape.Count < MaximumWalkDepth && visited.Add(current))
        {
            var (kind, next) = Next(current);
            shape.Add(kind);
            if (next is null)
            {
                return (current, shape, origins);
            }

            if (kind == TypeUseShapeKind.Collection)
            {
                origins.Add(current is IArrayTypeSymbol ? TypeUseCollectionOriginKind.Array : TypeUseCollectionOriginKind.Enumerable);
            }

            current = next;
        }

        return null;
    }

    static TypeUseDefinition Observe(ITypeSymbol type, DotNetAnalysisContext context, Func<INamedTypeSymbol, BackendScopeKey?>? scopeForType)
    {
        var shape = new List<TypeUseShapeKind>();
        var nodes = new List<TypeUseNodeObservation>();
        var current = type;
        while (true)
        {
            nodes.Add(NodeFor(current, context, scopeForType));
            var (kind, next) = Next(current);
            shape.Add(kind);
            if (next is null)
            {
                return new() { Name = nodes[^1].Name, ObservedTypeSubject = nodes[^1].Subject, ObservedScope = nodes[^1].Scope, Shape = [.. shape], Nodes = [.. nodes] };
            }

            current = next;
        }
    }

    static (TypeUseShapeKind Kind, ITypeSymbol? Next) Next(ITypeSymbol type)
    {
        if (type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable)
        {
            return (TypeUseShapeKind.Optional, nullable.TypeArguments[0]);
        }

        if (type.NullableAnnotation == NullableAnnotation.Annotated)
        {
            return (TypeUseShapeKind.Optional, type.WithNullableAnnotation(NullableAnnotation.NotAnnotated));
        }

        var (element, collection) = DotNetSymbols.CollectionElementOf(type);
        return collection ? (TypeUseShapeKind.Collection, element) : (TypeUseShapeKind.Named, null);
    }

    static TypeUseNodeObservation NodeFor(ITypeSymbol type, DotNetAnalysisContext context, Func<INamedTypeSymbol, BackendScopeKey?>? scopeForType)
    {
        if (type is not INamedTypeSymbol named)
        {
            return new() { Name = DotNetTypeShapes.TypeName(type) };
        }

        var subject = context.SubjectForType(named);
        return new()
        {
            Name = DotNetTypeShapes.TypeName(type),
            Subject = subject,
            Scope = subject is null ? null : scopeForType?.Invoke(named)
        };
    }
}
