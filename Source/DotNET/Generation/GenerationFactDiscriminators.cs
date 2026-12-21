// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation;

/// <summary>
/// Decides whether every public discriminator carried by an admitted fact is a defined, known value.
/// </summary>
internal static class GenerationFactDiscriminators
{
    public static bool AreSupported(GenerationFact fact) =>
        Supported(fact.Evidence.Strength, EvidenceStrength.Unknown) && FamilySupported(fact) && MixedSliceFallbackStructure.ForFact(fact);

    public static bool Supported<TEnum>(TEnum value, TEnum unknown)
        where TEnum : struct, Enum =>
        !EqualityComparer<TEnum>.Default.Equals(value, unknown) && Enum.IsDefined(value);

    static bool FamilySupported(GenerationFact fact) => fact switch
    {
        MethodDiagnosticProjectionFact projection => DiagnosticIntentValidation.Valid(projection),
        OccurrenceOmissionDiagnosticFact candidate => OccurrenceOmissionDiagnosticValidation.Valid(candidate),
        ArtifactFact or
        ArtifactPlacementFact or
        ArtifactDeclarationFact or
        ArtifactMemberDeclarationFact or
        ArtifactMemberTypeUseFact or
        TypeUseTargetOmittedFact or
        TypeUseBindingFact or
        ArtifactMemberRoleFact => ArtifactFamilySupported(fact),
        ConceptRepresentationFact or
        ConceptAttributeFact or
        ConceptValidationRuleFact => GenerationFactOtherFamilyDiscriminators.ConceptFamilySupported(fact),
        ValidatorDeclarationFact or ValidatorApplicabilityFact or ValidationActivationFact => GenerationFactOtherFamilyDiscriminators.ValidatorFamilySupported(fact),
        SpecificationScenarioFact or
        SpecificationStepFact or
        SpecificationValueFact => GenerationFactOtherFamilyDiscriminators.SpecificationFamilySupported(fact),
        _ => GenerationFactOtherFamilyDiscriminators.UsageFamilySupported(fact)
    };

    static bool ArtifactFamilySupported(GenerationFact fact) => fact switch
    {
        ArtifactFact artifact => Supported(artifact.Definition.Key.Kind, ArtifactKind.Unknown),
        ArtifactPlacementFact placement =>
            Supported(placement.Artifact.Kind, ArtifactKind.Unknown) &&
            Supported(placement.Placement.SliceKind, GenerationSliceKind.Unknown),
        ArtifactDeclarationFact declaration => Supported(declaration.Definition.Artifact.Kind, ArtifactKind.Unknown),
        _ => MemberFamilySupported(fact)
    };

    static bool MemberFamilySupported(GenerationFact fact) => fact switch
    {
        ArtifactMemberDeclarationFact member => Supported(member.Definition.Member.Artifact.Kind, ArtifactKind.Unknown),
        ArtifactMemberTypeUseFact typeUse =>
            Supported(typeUse.Definition.Member.Artifact.Kind, ArtifactKind.Unknown) &&
            typeUse.Definition.Type.Shape.All(shape => Supported(shape, TypeUseShapeKind.Unknown)),
        TypeUseBindingFact binding =>
            Supported(binding.Definition.Member.Artifact.Kind, ArtifactKind.Unknown) &&
            Supported(binding.Definition.Target.Kind, ArtifactKind.Unknown),
        ArtifactMemberRoleFact role =>
            Supported(role.Definition.Member.Artifact.Kind, ArtifactKind.Unknown) &&
            Supported(role.Definition.Role, ArtifactMemberRoleKind.Unknown),
        _ => TargetOmissionSupported(fact)
    };

    static bool TargetOmissionSupported(GenerationFact fact) => fact switch
    {
        TypeUseTargetOmittedFact omission => Supported(omission.Definition.Member.Artifact.Kind, ArtifactKind.Unknown),
        TypeUseCompatibilityProjectionFact projection => projection.Definition is { Version: 1, Profile: TypeUseCompatibilityProfile.OneLayerCollection },
        TypeUseBindingPolicyFact policy => TypeUseBindingPolicies.Supported(policy),
        _ => true
    };
}
