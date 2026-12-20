// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation;

/// <summary>
/// Decides whether the public discriminators carried by usage, observation, concept and specification facts are defined, known values.
/// </summary>
internal static class GenerationFactOtherFamilyDiscriminators
{
    public static bool UsageFamilySupported(GenerationFact fact) => fact switch
    {
        ArtifactSourcePlacementCandidateFact candidate => SourcePlacementCandidateStructure.Supported(candidate.Definition),
        ArtifactUsageDeclarationFact declaration => GenerationFactDiscriminators.Supported(declaration.Definition.Artifact.Kind, ArtifactKind.Unknown),
        EntryPointFact entry => GenerationFactDiscriminators.Supported(entry.Definition.Artifact.Kind, ArtifactKind.Unknown),
        MethodArtifactUsageFact usage => GenerationFactDiscriminators.Supported(usage.Definition.Kind, RelationshipKind.Unknown),
        _ => ObservationFamilySupported(fact)
    };

    public static bool ConceptFamilySupported(GenerationFact fact) => fact switch
    {
        ConceptRepresentationFact representation =>
            GenerationFactDiscriminators.Supported(representation.Definition.Kind, ConceptRepresentationKind.Unknown) &&
            (representation.Definition.Primitive is not { } primitive || GenerationFactDiscriminators.Supported(primitive, GenerationPrimitiveKind.Unknown)),
        ConceptAttributeFact attribute => GenerationFactDiscriminators.Supported(attribute.Definition.Kind, ConceptAttributeKind.Unknown),
        ConceptValidationRuleFact validation => GenerationFactDiscriminators.Supported(validation.Definition.Kind, ConceptValidationRuleKind.Unknown),
        _ => true
    };

    public static bool SpecificationFamilySupported(GenerationFact fact) => fact switch
    {
        SpecificationScenarioFact scenario => GenerationFactDiscriminators.Supported(scenario.Definition.TargetArtifact.Kind, ArtifactKind.Unknown),
        SpecificationStepFact step =>
            GenerationFactDiscriminators.Supported(step.Definition.Phase, SpecificationStepPhase.Unknown) &&
            GenerationFactDiscriminators.Supported(step.Definition.Kind, SpecificationStepKind.Unknown) &&
            (step.Definition.Artifact is not { } artifact || GenerationFactDiscriminators.Supported(artifact.Kind, ArtifactKind.Unknown)),
        SpecificationValueFact value => GenerationFactDiscriminators.Supported(value.Definition.Kind, SpecificationValueKind.Unknown),
        _ => true
    };

    static bool ObservationFamilySupported(GenerationFact fact) => fact switch
    {
        DeclarationInputMemberTypeUseFact typeUse => typeUse.Definition.Type.Shape.All(shape => GenerationFactDiscriminators.Supported(shape, TypeUseShapeKind.Unknown)),
        EntryPointInputTransferFact transfer => GenerationFactDiscriminators.Supported(transfer.Definition.Artifact.Kind, ArtifactKind.Unknown) && GenerationFactDiscriminators.Supported(transfer.Definition.Kind, RelationshipKind.Unknown),
        MethodExecutionClassificationFact classification => GenerationFactDiscriminators.Supported(classification.Definition.Kind, MethodExecutionKind.Unknown),
        RelationshipFact relationship => GenerationFactDiscriminators.Supported(relationship.Definition.Key.Kind, RelationshipKind.Unknown),
        _ => true
    };
}
