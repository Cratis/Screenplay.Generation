// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;

namespace Cratis.Screenplay.Generation;

internal static partial class AdapterContributionFreezer
{
    static GenerationFact? CentrallyDerivedFact(GenerationFact fact, string path, AdapterContributionAdmissionContext context)
    {
        context.Add(
            AdapterContributionAdmissionDiagnosticCode.CentrallyDerivedFactFamily,
            path,
            "Fact type 'ValidatorApplicationFact' is derived centrally by Generation and cannot be emitted by an adapter",
            fact.Id,
            fact.Subject);
        return null;
    }

    static GenerationFact FreezeValidatorFact(GenerationFact fact, FactEnvelope envelope, AdapterContributionAdmissionContext context)
    {
        var path = $"{envelope.Path}.Definition";
        return fact switch
        {
            ValidatorDeclarationFact declaration => new ValidatorDeclarationFact
            {
                Id = envelope.Id,
                Subject = envelope.Subject,
                Evidence = envelope.Evidence,
                Definition = FreezeValidatorDeclaration(declaration.Definition, path, context)
            },
            ValidatorApplicabilityFact applicability => new ValidatorApplicabilityFact
            {
                Id = envelope.Id,
                Subject = envelope.Subject,
                Evidence = envelope.Evidence,
                Definition = FreezeValidatorApplicability(applicability.Definition, path, context)
            },
            _ => new ValidationActivationFact
            {
                Id = envelope.Id,
                Subject = envelope.Subject,
                Evidence = envelope.Evidence,
                Definition = FreezeValidationActivation(((ValidationActivationFact)fact).Definition, path, context)
            }
        };
    }

    static ValidatorDeclarationDefinition FreezeValidatorDeclaration(
        ValidatorDeclarationDefinition? definition, string path, AdapterContributionAdmissionContext context)
    {
        if (definition is null)
        {
            context.Missing(path);
        }

        return new()
        {
            Validator = FreezeSubject(definition?.Validator, $"{path}.Validator", context),
            Library = definition?.Library ?? string.Empty,
            Visibility = definition?.Visibility ?? string.Empty,
            Rules = FreezeValidatorRules(definition?.Rules, $"{path}.Rules", context)
        };
    }

    static ValidatorApplicabilityDefinition FreezeValidatorApplicability(
        ValidatorApplicabilityDefinition? definition, string path, AdapterContributionAdmissionContext context)
    {
        if (definition is null)
        {
            context.Missing(path);
        }

        return new()
        {
            Validator = FreezeSubject(definition?.Validator, $"{path}.Validator", context),
            Target = FreezeArtifactKey(definition?.Target, $"{path}.Target", context)
        };
    }

    static ValidationActivationDefinition FreezeValidationActivation(
        ValidationActivationDefinition? definition, string path, AdapterContributionAdmissionContext context)
    {
        if (definition is null)
        {
            context.Missing(path);
        }

        return new()
        {
            EntryPoint = FreezeSubject(definition?.EntryPoint, $"{path}.EntryPoint", context),
            Library = definition?.Library ?? string.Empty,
            Visibilities = [.. FreezeStrings(definition?.Visibilities, $"{path}.Visibilities", context).Order(StringComparer.Ordinal)]
        };
    }

    static ImmutableArray<ValidatorRuleDefinition> FreezeValidatorRules(
        IReadOnlyList<ValidatorRuleDefinition>? rules, string path, AdapterContributionAdmissionContext context)
    {
        if (rules is null)
        {
            context.NullCollection(path);
            return [];
        }

        if (rules.Any(rule => rule is null))
        {
            context.Missing($"{path}[]");
        }

        return [.. rules
            .Where(rule => rule is not null)
            .Select(rule => rule with { RuleIdentity = rule.RuleIdentity ?? string.Empty })
            .OrderBy(rule => rule.RuleIdentity, StringComparer.Ordinal)];
    }
}
