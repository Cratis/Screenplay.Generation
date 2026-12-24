// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;

namespace Cratis.Screenplay.Generation;

static class GenerationReportFactFamilies
{
    public static ImmutableArray<(Type Type, string Family, Func<GenerationFact, GenerationReportPurpose> Purpose)> Entries { get; } =
    [
        Business<ArtifactFact>("artifact"),
        Business<ArtifactPlacementFact>("artifactPlacement"),
        Business<RelationshipFact>("relationship"),
        Business<ProductionMappingFact>("productionMapping"),
        Business<ConceptRepresentationFact>("conceptRepresentation"),
        Business<ConceptAttributeFact>("conceptAttribute"),
        Business<ConceptValidationRuleFact>("conceptValidationRule"),
        Business<SpecificationScenarioFact>("specificationScenario"),
        Business<SpecificationStepFact>("specificationStep"),
        Business<SpecificationValueFact>("specificationValue"),
        Business<BackendScopeFact>("backendScope"),
        Business<ArtifactDeclarationFact>("artifactDeclaration"),
        Business<ArtifactMemberDeclarationFact>("artifactMemberDeclaration"),
        Business<TypeUseBindingFact>("typeUseBinding"),
        Business<ValidatorApplicationFact>("validatorApplication"),
        (typeof(ArtifactMemberRoleFact), "artifactMemberRole", fact => ((ArtifactMemberRoleFact)fact).Definition.Role == ArtifactMemberRoleKind.EventSourceIdentifier
            ? GenerationReportPurpose.BusinessMeaning
            : GenerationReportPurpose.Realization),
        Realization<ArtifactMemberTypeUseFact>("artifactMemberTypeUse"),
        Realization<ArtifactUsageDeclarationFact>("artifactUsageDeclaration"),
        Realization<MethodArtifactUsageFact>("methodArtifactUsage"),
        Realization<EntryPointFact>("entryPoint"),
        Realization<MethodExecutionClassificationFact>("methodExecutionClassification"),
        Realization<MethodFactSupportFact>("methodFactSupport"),
        Realization<DeclarationInputMemberDeclarationFact>("declarationInputMemberDeclaration"),
        Realization<DeclarationInputMemberTypeUseFact>("declarationInputMemberTypeUse"),
        Realization<EntryPointInputTransferFact>("entryPointInputTransfer"),
        Realization<ArtifactSourcePlacementCandidateFact>("artifactSourcePlacementCandidate"),
        Realization<TypeUseBindingPolicyFact>("typeUseBindingPolicy"),
        Realization<TypeUseCompatibilityProjectionFact>("typeUseCompatibilityProjection"),
        Realization<ArtifactMemberRoleSelectionFact>("artifactMemberRoleSelection"),
        Realization<MethodDeclarationExecutionFact>("methodDeclarationExecution"),
        Realization<ValidatorDeclarationFact>("validatorDeclaration"),
        Realization<ValidatorApplicabilityFact>("validatorApplicability"),
        Realization<ValidationActivationFact>("validationActivation"),
        Uncertain<TypeUseTargetOmittedFact>("typeUseTargetOmitted"),
        Uncertain<DeclarationInputMemberTargetOmittedFact>("declarationInputMemberTargetOmitted"),
        Uncertain<OccurrenceOmissionDiagnosticFact>("occurrenceOmissionDiagnostic"),
        Uncertain<MethodDiagnosticProjectionFact>("methodDiagnosticProjection")
    ];

    static ImmutableDictionary<Type, (string Family, Func<GenerationFact, GenerationReportPurpose> Purpose)> ByType { get; } =
        Entries.ToImmutableDictionary(entry => entry.Type, entry => (entry.Family, entry.Purpose));

    public static (string Family, GenerationReportPurpose Purpose)? For(GenerationFact fact) => ByType.TryGetValue(fact.GetType(), out var entry)
        ? (entry.Family, entry.Purpose(fact))
        : null;

    public static GenerationReportDisposition For(GenerationFactDisposition disposition) => disposition switch
    {
        GenerationFactDisposition.Lowered or GenerationFactDisposition.PartiallyLowered => GenerationReportDisposition.Represented,
        GenerationFactDisposition.ProvenanceOnly => GenerationReportDisposition.ReportOnly,
        GenerationFactDisposition.OmittedWithDiagnostic => GenerationReportDisposition.NotRepresented,
        GenerationFactDisposition.Conflicted => GenerationReportDisposition.Unresolved,
        _ => GenerationReportDisposition.Unknown
    };

    static (Type, string, Func<GenerationFact, GenerationReportPurpose>) Business<T>(string family)
        where T : GenerationFact =>
        (typeof(T), family, _ => GenerationReportPurpose.BusinessMeaning);

    static (Type, string, Func<GenerationFact, GenerationReportPurpose>) Realization<T>(string family)
        where T : GenerationFact =>
        (typeof(T), family, _ => GenerationReportPurpose.Realization);

    static (Type, string, Func<GenerationFact, GenerationReportPurpose>) Uncertain<T>(string family)
        where T : GenerationFact =>
        (typeof(T), family, _ => GenerationReportPurpose.Uncertain);
}
