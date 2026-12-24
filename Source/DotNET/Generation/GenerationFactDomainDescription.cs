// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation;

/// <summary>
/// Names the subject and family of an admitted fact outside the artifact families for the diagnostics raised about it.
/// </summary>
internal static class GenerationFactDomainDescription
{
    public static SubjectId DomainSubject(GenerationFact fact) => fact switch
    {
        RelationshipFact relationship => relationship.Definition.Key.Source,
        ProductionMappingFact production => production.Definition.Production.Source,
        ArtifactMemberRoleSelectionFact selection => selection.Definition?.Artifact?.Subject ?? fact.Subject,
        _ => GenerationFactConceptDescription.ConceptSubject(fact)
    };

    public static string UsageFamily(GenerationFact fact) => fact switch
    {
        BackendScopeFact => "backend scope",
        ArtifactUsageDeclarationFact => "artifact usage declaration",
        MethodArtifactUsageFact => "method artifact usage",
        MethodDeclarationExecutionFact => "method declaration execution",
        ArtifactMemberRoleSelectionFact => "artifact member role selection",
        _ => ObservationFamily(fact)
    };

    static string ObservationFamily(GenerationFact fact) => fact switch
    {
        MethodExecutionClassificationFact => "method execution classification",
        MethodFactSupportFact => "method fact support",
        DeclarationInputMemberDeclarationFact => "declaration input member",
        DeclarationInputMemberTypeUseFact => "declaration input member type",
        _ => EntryPointFamily(fact)
    };

    static string EntryPointFamily(GenerationFact fact) => fact switch
    {
        EntryPointInputTransferFact => "entry input transfer",
        EntryPointFact => "entry point",
        RelationshipFact => "relationship",
        ProductionMappingFact => "production mapping",
        ValidatorDeclarationFact => "validator declaration",
        ValidatorApplicabilityFact => "validator applicability",
        ValidationActivationFact => "validation activation",
        ValidatorApplicationFact => "validator application",
        _ => GenerationFactConceptDescription.DomainFamily(fact)
    };
}
