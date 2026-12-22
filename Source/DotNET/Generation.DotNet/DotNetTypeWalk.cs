// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;

namespace Cratis.Screenplay.Generation.DotNet;

/// <summary>Walks the optional and collection layers of a type use, ending also for types that are collections of themselves.</summary>
static class DotNetTypeWalk
{
    // Declarations can multiply finite layers even at a shallow use site. Leave room for those walks,
    // but accept that some finite chains will still hit this bound.
    const int MinimumOccurrences = 256;
    const int OccurrencesPerTypeNode = 64;

    /// <summary>Gets every layer from the outermost wrapper to the terminal.</summary>
    /// <param name="type">The type at the use site.</param>
    /// <returns>The layers, and whether the terminal is a collection named because its own elements never end.</returns>
    public static (IReadOnlyList<(ITypeSymbol Type, TypeUseShapeKind Kind)> Layers, bool Repeats) Of(ITypeSymbol type)
    {
        List<(ITypeSymbol Type, TypeUseShapeKind Kind)> layers = [];
        var current = type;
        var inCollection = false;
        var checkedCollectionTail = false;
        while (true)
        {
            var (kind, next) = Next(current);

            // The first collection layer is always taken, which keeps the walk in agreement with the one-layer type reference.
            // Once a lookahead reaches the end, the remaining suffixes are finite too.
            var checkCollectionTail = !checkedCollectionTail && inCollection && kind == TypeUseShapeKind.Collection && current is INamedTypeSymbol;
            var repeats = checkCollectionTail && NeverEnds(current);
            if (next is null || repeats)
            {
                layers.Add((current, TypeUseShapeKind.Named));
                return (layers, repeats);
            }

            checkedCollectionTail |= checkCollectionTail;
            inCollection |= kind == TypeUseShapeKind.Collection;
            layers.Add((current, kind));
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

    // A self-referencing type revisits a symbol. An expanding generic never does, but keeps repeating the same declaration.
    static bool NeverEnds(ITypeSymbol type)
    {
        var allowance = Math.Max(MinimumOccurrences, OccurrencesPerTypeNode * SizeOf(type));
        var visited = new HashSet<ITypeSymbol>(SymbolEqualityComparer.IncludeNullability);
        var occurrences = new Dictionary<ISymbol, int>(SymbolEqualityComparer.Default);
        var current = type;
        while (Next(current).Next is { } next)
        {
            if (!visited.Add(current) || (current is INamedTypeSymbol named && Count(occurrences, named.OriginalDefinition) > allowance))
            {
                return true;
            }

            current = next;
        }

        return false;
    }

    static int Count(Dictionary<ISymbol, int> occurrences, ISymbol declaration) =>
        occurrences[declaration] = occurrences.GetValueOrDefault(declaration) + 1;

    // The distinct types a type is written with. Shared parts are visited once.
    static int SizeOf(ITypeSymbol type)
    {
        var seen = new HashSet<ITypeSymbol>(SymbolEqualityComparer.IncludeNullability);
        var pending = new Stack<ITypeSymbol>([type]);
        while (pending.TryPop(out var current))
        {
            if (seen.Add(current))
            {
                foreach (var part in PartsOf(current))
                {
                    pending.Push(part);
                }
            }
        }

        return seen.Count;
    }

    static IEnumerable<ITypeSymbol> PartsOf(ITypeSymbol type) => type switch
    {
        IArrayTypeSymbol array => [array.ElementType],
        INamedTypeSymbol { ContainingType: { } containing } named => named.TypeArguments.Append(containing),
        INamedTypeSymbol named => named.TypeArguments,
        _ => []
    };
}
