// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation;

static class AdapterFactAdmissionValidator
{
    public static void Validate(
        GenerationFact fact,
        string path,
        AdapterContributionAdmissionContext context)
    {
        switch (fact)
        {
            case ArtifactFact artifact:
                ArtifactFactAdmissionValidator.Validate(artifact, path, context);
                break;
            case ArtifactSourcePlacementCandidateFact candidate:
                SourcePlacementCandidateAdmissionValidator.Validate(candidate, path, context);
                break;
            case ArtifactPlacementFact placement:
                ArtifactFactAdmissionValidator.Validate(placement, path, context);
                break;
            case ArtifactDeclarationFact declaration:
                GranularFactAdmissionValidator.Validate(declaration, path, context);
                break;
            default:
                ValidateMemberFamily(fact, path, context);
                break;
        }
    }

    static void ValidateMemberFamily(GenerationFact fact, string path, AdapterContributionAdmissionContext context)
    {
        if (fact is ArtifactMemberDeclarationFact member)
        {
            ArtifactMemberFactAdmission.Validate(member, path, context);
        }
        else if (fact is ArtifactMemberTypeUseFact typeUse)
        {
            ArtifactMemberFactAdmission.Validate(typeUse, path, context);
        }
        else if (fact is TypeUseBindingFact binding)
        {
            ArtifactMemberFactAdmission.Validate(binding, path, context);
        }
        else if (fact is ArtifactMemberRoleFact role)
        {
            GranularFactAdmissionValidator.Validate(role, path, context);
        }
        else
        {
            ValidateTypeUseOmission(fact, path, context);
        }
    }

    static void ValidateTypeUseOmission(GenerationFact fact, string path, AdapterContributionAdmissionContext context)
    {
        if (fact is TypeUseTargetOmittedFact omission)
        {
            ArtifactMemberFactAdmission.Validate(omission, path, context);
        }
        else if (fact is DeclarationInputMemberTargetOmittedFact declarationOmission)
        {
            DeclarationInputMemberTargetOmissionAdmission.Validate(declarationOmission, path, context);
        }
        else if (fact is TypeUseCompatibilityProjectionFact projection)
        {
            TypeUseCompatibilityProjectionAdmission.ValidateShape(projection, path, context);
        }
        else if (fact is TypeUseBindingPolicyFact policy)
        {
            TypeUseBindingPolicyAdmission.ValidateShape(policy, path, context);
        }
        else if (IsDiagnosticIntent(fact))
        {
            ValidateDiagnosticIntent(fact, path, context);
        }
        else
        {
            DomainFactAdmissionValidator.Validate(fact, path, context);
        }
    }

    static bool IsDiagnosticIntent(GenerationFact fact) => fact is MethodDiagnosticProjectionFact or OccurrenceOmissionDiagnosticFact;

    static void ValidateDiagnosticIntent(GenerationFact fact, string path, AdapterContributionAdmissionContext context)
    {
        if (fact is OccurrenceOmissionDiagnosticFact candidate)
        {
            OccurrenceOmissionDiagnosticAdmissionValidator.ValidateShape(candidate, path, context);
            return;
        }

        DiagnosticIntentAdmissionValidator.ValidateShape(fact, path, context);
    }
}
