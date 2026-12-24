// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation;

internal static partial class GenerationFactSemanticKey
{
    static string? GranularKey(GenerationFact fact) => fact switch
    {
        ArtifactMemberTypeUseFact typeUse => ArtifactMemberTypeUse(typeUse.Definition),
        TypeUseBindingFact binding => TypeUseBinding(binding.Definition),
        ArtifactMemberRoleFact role => ArtifactMemberRole(role.Definition),
        _ => UsageKey(fact)
    };

    static string? UsageKey(GenerationFact fact) => fact switch
    {
        ArtifactUsageDeclarationFact declaration => Structural.SemanticKey("artifact-usage-declaration", Structural.ArtifactUsageDeclaration(declaration.Definition)),
        MethodArtifactUsageFact usage => Structural.SemanticKey("method-artifact-usage", Structural.MethodArtifactUsage(usage.Definition)),
        EntryPointFact entry => Structural.SemanticKey("entry-point", Structural.EntryPoint(entry.Definition)),
        _ => DomainKey(fact)
    };

    static string? DomainKey(GenerationFact fact) => fact switch
    {
        RelationshipFact relationship => Relationship(relationship.Definition),
        ProductionMappingFact production => ProductionMapping(production.Definition),
        ConceptRepresentationFact representation => ConceptRepresentation(representation.Definition),
        ConceptAttributeFact attribute => ConceptAttribute(attribute.Definition),
        ConceptValidationRuleFact validation => ConceptValidationRule(validation.Definition),
        ValidatorApplicationFact { Definition: { } definition } => ValidatorApplication(definition),
        _ => SpecificationKey(fact)
    };

    static string? SpecificationKey(GenerationFact fact) => fact switch
    {
        SpecificationScenarioFact scenario => SpecificationScenario(scenario.Definition),
        SpecificationStepFact step => SpecificationStep(step.Definition),
        SpecificationValueFact value => SpecificationValue(value.Definition),
        _ => null
    };
}
