// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation;

static class DomainFactAdmissionValidator
{
    public static void Validate(GenerationFact fact, string path, AdapterContributionAdmissionContext context)
    {
        switch (fact)
        {
            case DeclarationInputMemberDeclarationFact or DeclarationInputMemberTypeUseFact or EntryPointInputTransferFact or MethodDeclarationExecutionFact:
                DeclarationInputMemberAdmissionValidator.Validate(fact, path, context);
                break;
            case BackendScopeFact scope:
                BackendScopeFactAdmissionValidator.Validate(scope, path, context);
                break;
            case ArtifactUsageDeclarationFact or MethodArtifactUsageFact or EntryPointFact:
                ArtifactUsageAdmissionValidator.Validate(fact, path, context);
                break;
            case RelationshipFact relationship:
                ValidateRelationship(relationship, path, context);
                break;
            case ProductionMappingFact production:
                ProductionMappingFactAdmissionValidator.Validate(production, path, context);
                break;
            default:
                ValidateConceptFamily(fact, path, context);
                break;
        }
    }

    static void ValidateRelationship(RelationshipFact relationship, string path, AdapterContributionAdmissionContext context)
    {
        BackendScopeFactAdmissionValidator.ValidateKey(relationship.Definition.Key.SourceScope, $"{path}.Definition.Key.SourceScope", (relationship.Id, relationship.Subject), context);
        BackendScopeFactAdmissionValidator.ValidateKey(relationship.Definition.Key.TargetScope, $"{path}.Definition.Key.TargetScope", (relationship.Id, relationship.Subject), context);
        RelationshipFactAdmissionValidator.Validate(relationship, path, context);
    }

    static void ValidateConceptFamily(GenerationFact fact, string path, AdapterContributionAdmissionContext context)
    {
        switch (fact)
        {
            case ConceptRepresentationFact representation:
                ConceptFactAdmissionValidator.Validate(representation, path, context);
                break;
            case ConceptAttributeFact attribute:
                ConceptFactAdmissionValidator.Validate(attribute, path, context);
                break;
            case ConceptValidationRuleFact validation:
                ConceptFactAdmissionValidator.Validate(validation, path, context);
                break;
            case ValidatorDeclarationFact or ValidatorApplicabilityFact or ValidationActivationFact:
                ValidatorFactAdmissionValidator.Validate(fact, path, context);
                break;
            default:
                ValidateSpecificationFamily(fact, path, context);
                break;
        }
    }

    static void ValidateSpecificationFamily(GenerationFact fact, string path, AdapterContributionAdmissionContext context)
    {
        switch (fact)
        {
            case SpecificationScenarioFact scenario:
                SpecificationFactAdmissionValidator.Validate(scenario, path, context);
                break;
            case SpecificationStepFact step:
                SpecificationFactAdmissionValidator.Validate(step, path, context);
                break;
            case SpecificationValueFact value:
                SpecificationFactAdmissionValidator.Validate(value, path, context);
                break;
            case ArtifactMemberRoleSelectionFact selection:
                ArtifactMemberRoleSelectionAdmission.ValidateShape(selection, path, context);
                break;
        }
    }
}
