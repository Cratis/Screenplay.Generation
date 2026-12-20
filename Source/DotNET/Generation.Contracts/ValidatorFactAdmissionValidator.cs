// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation;

/// <summary>Checks validator fact ownership, operands and required source evidence.</summary>
static class ValidatorFactAdmissionValidator
{
    public static void Validate(GenerationFact fact, string path, AdapterContributionAdmissionContext context)
    {
        var definitionPath = $"{path}.Definition";
        switch (fact)
        {
            case ValidatorDeclarationFact declaration:
                ValidateDeclaration(declaration, definitionPath, context);
                RequireSource(fact, path, context);
                break;
            case ValidatorApplicabilityFact applicability:
                ValidateOwner(fact, applicability.Definition.Validator, $"{definitionPath}.Validator", context);
                AdapterContributionAdmissionValidator.ValidateArtifactKey(applicability.Definition.Target, $"{definitionPath}.Target", fact.Id, context);
                break;
            case ValidationActivationFact activation:
                ValidateActivation(activation, definitionPath, context);
                RequireSource(fact, path, context);
                break;
        }
    }

    static void ValidateDeclaration(ValidatorDeclarationFact fact, string path, AdapterContributionAdmissionContext context)
    {
        var definition = fact.Definition;
        ValidateOwner(fact, definition.Validator, $"{path}.Validator", context);
        ValidateKey(fact, definition.Library, $"{path}.Library", context);
        ValidateKey(fact, definition.Visibility, $"{path}.Visibility", context);
        var identities = new HashSet<string>(StringComparer.Ordinal);
        foreach (var rule in definition.Rules)
        {
            var identity = AdapterContributionFreezer.StablePathComponent(rule.RuleIdentity, "invalid-rule-identity");
            var rulePath = $"{path}.Rules[{identity}]";
            AdapterContributionAdmissionValidator.ValidateRequiredText(rule.RuleIdentity, $"{rulePath}.RuleIdentity", (fact.Id, fact.Subject), context);
            if (!identities.Add(rule.RuleIdentity))
            {
                InvalidOperand(fact, $"{rulePath}.RuleIdentity", "Validator rule identities must be unique within a declaration", context);
            }

            context.Enum(rule.Kind, ValidatorRuleKind.Unknown, $"{rulePath}.Kind", fact.Id, fact.Subject);
        }
    }

    static void ValidateActivation(ValidationActivationFact fact, string path, AdapterContributionAdmissionContext context)
    {
        ValidateOwner(fact, fact.Definition.EntryPoint, $"{path}.EntryPoint", context);
        ValidateKey(fact, fact.Definition.Library, $"{path}.Library", context);
        foreach (var visibility in fact.Definition.Visibilities)
        {
            ValidateKey(fact, visibility, $"{path}.Visibilities", context);
        }
    }

    static void ValidateOwner(GenerationFact fact, SubjectId owner, string path, AdapterContributionAdmissionContext context)
    {
        AdapterContributionAdmissionValidator.ValidateSubject(owner, path, fact.Id, context);
        if (fact.Subject != owner)
        {
            context.Add(AdapterContributionAdmissionDiagnosticCode.OwnershipMismatch, path, "The definition owner must equal the fact subject", fact.Id, fact.Subject);
        }
    }

    static void ValidateKey(GenerationFact fact, string value, string path, AdapterContributionAdmissionContext context)
    {
        if (value.Length == 0 || !value.All(character => character is (>= 'a' and <= 'z') or (>= '0' and <= '9') or '.' or '-'))
        {
            InvalidOperand(fact, path, "Validator library and visibility keys must contain only lower-case ASCII letters, digits, dots or hyphens", context);
        }
    }

    static void RequireSource(GenerationFact fact, string path, AdapterContributionAdmissionContext context)
    {
        // Non-null evidence is checked against the host's authority by ordinary fact admission.
        if (fact.Evidence.Source is null)
        {
            context.Add(AdapterContributionAdmissionDiagnosticCode.SourceAuthorityRequired, $"{path}.Evidence.Source", "Validator declarations and validation activation require authoritative source evidence", fact.Id, fact.Subject);
        }
    }

    static void InvalidOperand(GenerationFact fact, string path, string message, AdapterContributionAdmissionContext context) =>
        context.Add(AdapterContributionAdmissionDiagnosticCode.InvalidKindOperand, path, message, fact.Id, fact.Subject);
}
