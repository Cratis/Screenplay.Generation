// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation;

/// <summary>
/// Represents everything stated about the property mappings of one production.
/// </summary>
/// <param name="Production">The production identity.</param>
/// <param name="Definitions">The distinct mapping sets in deterministic order.</param>
/// <param name="Facts">The identities of every contributing fact.</param>
/// <param name="Evidence">All ordered evidence of the contributing facts.</param>
internal sealed record ResolvedProductionMapping(
    RelationshipKey Production,
    IReadOnlyList<ProductionMappingDefinition> Definitions,
    IReadOnlyList<FactId> Facts,
    IReadOnlyList<Evidence> Evidence)
{
    /// <summary>
    /// Gets a value indicating whether the contributed mapping sets disagree.
    /// </summary>
    public bool IsConflicted => Definitions.Count > 1;

    /// <summary>
    /// Gets the source of the first evidence that has one.
    /// </summary>
    public SourceRange? Source => Evidence.Select(_ => _.Source).FirstOrDefault(_ => _ is not null);
}

/// <summary>
/// Groups production mapping facts by production and reports disagreement between them.
/// </summary>
internal static class ProductionMappingResolver
{
    public static ResolvedProductionMapping[] Resolve(
        IEnumerable<ProductionMappingFact> facts,
        List<GenerationDiagnostic> diagnostics) =>
    [
        .. facts
            .GroupBy(_ => Structural.RelationshipKey(_.Definition.Production), StringComparer.Ordinal)
            .OrderBy(_ => Canonical.RelationshipKey(_.First().Definition.Production), StringComparer.Ordinal)
            .ThenBy(_ => _.Key, StringComparer.Ordinal)
            .Select(group =>
            {
                var resolved = Resolve([.. group]);
                if (resolved.IsConflicted)
                {
                    diagnostics.Add(ConflictFor(resolved));
                }

                return resolved;
            })
    ];

    static ResolvedProductionMapping Resolve(ProductionMappingFact[] facts)
    {
        var definitions = facts
            .GroupBy(_ => Structural.ProductionMapping(_.Definition), StringComparer.Ordinal)
            .OrderBy(_ => _.Key, StringComparer.Ordinal)
            .Select(_ => _.First().Definition)
            .ToArray();

        return new(
            definitions[0].Production,
            definitions,
            [.. facts.Select(_ => _.Id).Distinct().OrderBy(_ => _.Value, StringComparer.Ordinal)],
            [.. facts.Select(_ => _.Evidence).OrderBy(Canonical.Evidence, StringComparer.Ordinal)]);
    }

    static GenerationDiagnostic ConflictFor(ResolvedProductionMapping mapping) => new()
    {
        Code = GenerationDiagnosticCodes.ConflictingProductionMapping,
        Severity = GenerationDiagnosticSeverity.Error,
        Outcome = GenerationDiagnosticOutcome.Conflict,
        Message = $"Production from '{mapping.Production.Source.Value}' to '{mapping.Production.Target.Value}' has {mapping.Definitions.Count} incompatible property mappings",
        Facts = [.. mapping.Facts],
        Source = mapping.Source,
        Subject = mapping.Production.Source
    };
}
