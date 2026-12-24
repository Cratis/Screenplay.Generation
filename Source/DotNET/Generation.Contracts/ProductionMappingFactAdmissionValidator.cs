// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation;

static class ProductionMappingFactAdmissionValidator
{
    public static void Validate(
        ProductionMappingFact fact,
        string path,
        AdapterContributionAdmissionContext context)
    {
        var key = fact.Definition.Production;
        var keyPath = $"{path}.Definition.Production";
        BackendScopeFactAdmissionValidator.ValidateKey(key.SourceScope, $"{keyPath}.SourceScope", (fact.Id, fact.Subject), context);
        BackendScopeFactAdmissionValidator.ValidateKey(key.TargetScope, $"{keyPath}.TargetScope", (fact.Id, fact.Subject), context);
        context.Enum(key.Kind, RelationshipKind.Unknown, $"{keyPath}.Kind", fact.Id, fact.Subject);
        if (key.Kind != RelationshipKind.Produces && key.Kind != RelationshipKind.Unknown && Enum.IsDefined(key.Kind))
        {
            InvalidOperand(fact, $"{keyPath}.Kind", "Production mappings require a Produces relationship", context);
        }

        AdapterContributionAdmissionValidator.ValidateSubject(key.Source, $"{keyPath}.Source", fact.Id, context);
        AdapterContributionAdmissionValidator.ValidateSubject(key.Target, $"{keyPath}.Target", fact.Id, context);
        if (key.Source != fact.Subject)
        {
            context.Add(
                AdapterContributionAdmissionDiagnosticCode.OwnershipMismatch,
                $"{keyPath}.Source",
                $"Production source '{key.Source.Value}' does not equal fact subject '{fact.Subject.Value}'",
                fact.Id,
                fact.Subject);
        }

        ValidateMappings(fact, $"{path}.Definition.Mappings", context);
    }

    static void ValidateMappings(ProductionMappingFact fact, string path, AdapterContributionAdmissionContext context)
    {
        var mapped = new HashSet<string>(StringComparer.Ordinal);
        for (var index = 0; index < fact.Definition.Mappings.Count; index++)
        {
            var mapping = fact.Definition.Mappings[index];
            var mappingPath = $"{path}[{index}]";
            context.Enum(mapping.SourceKind, EventPropertySourceKind.Unknown, $"{mappingPath}.SourceKind", fact.Id, fact.Subject);
            if (string.IsNullOrWhiteSpace(mapping.SourceProperty))
            {
                InvalidOperand(fact, $"{mappingPath}.SourceProperty", "Production mappings require a source property name", context);
            }

            if (string.IsNullOrWhiteSpace(mapping.EventProperty))
            {
                InvalidOperand(fact, $"{mappingPath}.EventProperty", "Production mappings require an event property name", context);
            }
            else if (!mapped.Add(mapping.EventProperty))
            {
                InvalidOperand(fact, $"{mappingPath}.EventProperty", $"Event property '{mapping.EventProperty}' is mapped more than once", context);
            }
        }
    }

    static void InvalidOperand(
        ProductionMappingFact fact,
        string path,
        string message,
        AdapterContributionAdmissionContext context) =>
        context.Add(AdapterContributionAdmissionDiagnosticCode.InvalidKindOperand, path, message, fact.Id, fact.Subject);
}
