// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;

namespace Cratis.Screenplay.Generation;

/// <summary>
/// Resolves a represented fact to the identity of the meaning entry it contributed to.
/// </summary>
/// <param name="run">The generation run whose facts are linked.</param>
/// <param name="ids">The meaning identity of each projected syntax node, by reference.</param>
internal sealed class GenerationReportMeaningLinks(GenerationRun run, IReadOnlyDictionary<object, string> ids)
{
    public ImmutableArray<string> For(GenerationFactRecord record)
    {
        if (record.Disposition is not (GenerationFactDisposition.Lowered or GenerationFactDisposition.PartiallyLowered))
        {
            return [];
        }

        return
        [
            .. Keys(record.Fact)
                .SelectMany(key => run.Coverage.Declarations.TryGetValue(key, out var declarations) ? declarations : [])
                .SelectMany(Id)
                .Distinct(StringComparer.Ordinal)
        ];
    }

    IEnumerable<string> Keys(GenerationFact fact)
    {
        var graph = run.Definition.Graph;
        return fact switch
        {
            TypeUseBindingFact binding => Declarations(fact, binding.Definition.Member)
                .Where(declaration => run.Coverage.TypeTargets.Contains((declaration, binding.Definition.Member.Name, binding.Definition.Target))),
            ArtifactMemberRoleFact role => Declarations(fact, role.Definition.Member)
                .Where(declaration => run.Coverage.Identifiers.Contains((declaration, role.Definition.Member.Name))),
            _ => PlacementNormalization.SemanticKey(fact, graph) is { } key ? [key] : []
        };
    }

    IEnumerable<string> Declarations(GenerationFact fact, ArtifactMemberKey member) =>
        GenerationFactDispositionCalculator
            .AppliedVariants(run.Definition.Graph, member.Artifact, fact.Id)
            .Select(variant => GenerationFactSemanticKey.Artifact(variant.Definition));

    IEnumerable<string> Id(string declaration) =>
        run.Coverage.Syntax.TryGetValue(declaration, out var syntax) && ids.TryGetValue(syntax, out var id) ? [id] : [];
}
