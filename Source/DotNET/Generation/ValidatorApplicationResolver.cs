// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation;

/// <summary>Materializes the rules from the exact declarations cited by each derived application.</summary>
static class ValidatorApplicationResolver
{
    public static ResolvedValidatorApplication[] Resolve(IEnumerable<GenerationFact> facts, IEnumerable<GenerationFactRecord> derivation)
    {
        var declarations = facts.OfType<ValidatorDeclarationFact>().ToLookup(fact => fact.Id);
        return [.. derivation.Where(record => record.Fact is ValidatorApplicationFact && record.Lineage is { Producer: var producer } && producer == ValidatorApplicationDerivation.Rule)
            .Select(record => (Fact: (ValidatorApplicationFact)record.Fact, Lineage: record.Lineage!))
            .GroupBy(record => Canonical.ValidatorApplicationKey(record.Fact.Definition), StringComparer.Ordinal)
            .OrderBy(group => group.Key, StringComparer.Ordinal)
            .Select(group => new ResolvedValidatorApplication
            {
                Key = group.Key,
                Variants = [.. group.GroupBy(record => Canonical.ValidatorApplication(record.Fact.Definition), StringComparer.Ordinal)
                    .OrderBy(variant => variant.Key, StringComparer.Ordinal)
                    .Select(variant => BuildVariant(variant, declarations))]
            })];
    }

    static ResolvedValidatorApplicationVariant BuildVariant(
        IEnumerable<(ValidatorApplicationFact Fact, GenerationFactLineage Lineage)> records,
        ILookup<FactId, ValidatorDeclarationFact> declarations)
    {
        var applications = records.ToArray();
        var definition = applications[0].Fact.Definition;
        var inputs = applications.SelectMany(record => record.Lineage.Inputs).Distinct().ToArray();
        var rules = inputs.SelectMany(id => declarations[id])
            .Where(fact => fact.Definition.Validator == definition.Validator)
            .SelectMany(fact => fact.Definition.Rules)
            .Where(rule => definition.RuleIdentities.Contains(rule.RuleIdentity, StringComparer.Ordinal))
            .DistinctBy(Structural.ValidatorRule, StringComparer.Ordinal)
            .OrderBy(rule => rule.RuleIdentity, StringComparer.Ordinal);
        return new()
        {
            Definition = definition,
            Rules = [.. rules],
            SupportingFacts = [.. inputs.Concat(applications.Select(record => record.Fact.Id)).Distinct().OrderBy(id => id.Value, StringComparer.Ordinal)],
            Evidence = [.. applications.SelectMany(record => record.Lineage.Evidence).DistinctBy(Canonical.Evidence, StringComparer.Ordinal).OrderBy(Canonical.Evidence, StringComparer.Ordinal)]
        };
    }
}
