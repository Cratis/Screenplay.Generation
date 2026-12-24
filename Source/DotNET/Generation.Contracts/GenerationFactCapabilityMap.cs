// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation;

/// <summary>
/// Maps each fact family to the capability an adapter must declare to emit it.
/// </summary>
static class GenerationFactCapabilityMap
{
    static readonly (Type Family, GenerationFactCapability Capability)[] _families =
    [
        (typeof(ArtifactFact), GenerationFactCapability.Artifact),
        (typeof(ArtifactPlacementFact), GenerationFactCapability.ArtifactPlacement),
        (typeof(ArtifactSourcePlacementCandidateFact), GenerationFactCapability.ArtifactSourcePlacementCandidate),
        (typeof(RelationshipFact), GenerationFactCapability.Relationship),
        (typeof(ProductionMappingFact), GenerationFactCapability.ProductionMapping),
        (typeof(ConceptRepresentationFact), GenerationFactCapability.ConceptRepresentation),
        (typeof(ConceptAttributeFact), GenerationFactCapability.ConceptAttribute),
        (typeof(ConceptValidationRuleFact), GenerationFactCapability.ConceptValidationRule),
        (typeof(SpecificationScenarioFact), GenerationFactCapability.SpecificationScenario),
        (typeof(SpecificationStepFact), GenerationFactCapability.SpecificationStep),
        (typeof(SpecificationValueFact), GenerationFactCapability.SpecificationValue),
        (typeof(ArtifactDeclarationFact), GenerationFactCapability.ArtifactDeclaration),
        (typeof(ArtifactMemberDeclarationFact), GenerationFactCapability.ArtifactMemberDeclaration),
        (typeof(ArtifactMemberTypeUseFact), GenerationFactCapability.ArtifactMemberTypeUse),
        (typeof(TypeUseBindingFact), GenerationFactCapability.TypeUseBinding),
        (typeof(ArtifactMemberRoleFact), GenerationFactCapability.ArtifactMemberRole),
        (typeof(MethodDiagnosticProjectionFact), GenerationFactCapability.MethodDiagnosticProjection),
        (typeof(OccurrenceOmissionDiagnosticFact), GenerationFactCapability.OccurrenceOmissionDiagnostic),
        (typeof(TypeUseTargetOmittedFact), GenerationFactCapability.TypeUseTargetOmitted),
        (typeof(TypeUseBindingPolicyFact), GenerationFactCapability.TypeUseBindingPolicy),
        (typeof(DeclarationInputMemberTargetOmittedFact), GenerationFactCapability.DeclarationInputMemberTargetOmitted),
        (typeof(TypeUseCompatibilityProjectionFact), GenerationFactCapability.TypeUseCompatibilityProjection),
        (typeof(ArtifactMemberRoleSelectionFact), GenerationFactCapability.ArtifactMemberRoleSelection),
        (typeof(ArtifactUsageDeclarationFact), GenerationFactCapability.ArtifactUsageDeclaration),
        (typeof(MethodArtifactUsageFact), GenerationFactCapability.MethodArtifactUsage),
        (typeof(EntryPointFact), GenerationFactCapability.EntryPoint),
        (typeof(BackendScopeFact), GenerationFactCapability.BackendScope),
        (typeof(MethodExecutionClassificationFact), GenerationFactCapability.MethodExecutionClassification),
        (typeof(MethodFactSupportFact), GenerationFactCapability.MethodFactSupport),
        (typeof(DeclarationInputMemberDeclarationFact), GenerationFactCapability.DeclarationInputMemberDeclaration),
        (typeof(DeclarationInputMemberTypeUseFact), GenerationFactCapability.DeclarationInputMemberTypeUse),
        (typeof(EntryPointInputTransferFact), GenerationFactCapability.EntryPointInputTransfer),
        (typeof(MethodDeclarationExecutionFact), GenerationFactCapability.MethodDeclarationExecution),
        (typeof(ValidatorDeclarationFact), GenerationFactCapability.ValidatorDeclaration),
        (typeof(ValidatorApplicabilityFact), GenerationFactCapability.ValidatorApplicability),
        (typeof(ValidationActivationFact), GenerationFactCapability.ValidationActivation),
    ];

    /// <summary>
    /// Gets the capability required to emit the given fact.
    /// </summary>
    /// <param name="fact">The fact to classify.</param>
    /// <returns>The required capability, or <see cref="GenerationFactCapability.Unknown"/> for an unrecognized family.</returns>
    public static GenerationFactCapability For(GenerationFact fact)
    {
        foreach (var (family, capability) in _families)
        {
            if (family.IsInstanceOfType(fact))
            {
                return capability;
            }
        }

        return GenerationFactCapability.Unknown;
    }
}
