// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation;

static class BackendScopeObservationReferences
{
    public static IEnumerable<BackendScopeKey?> DiagnosticScopes(GenerationFact fact) => fact switch
    {
        MethodDiagnosticProjectionFact projection => [projection.Definition.Scope],
        OccurrenceOmissionDiagnosticFact candidate => [candidate.Definition?.Occurrence?.Scope],
        _ => ObservationScopes(fact)
    };

    public static IEnumerable<BackendScopeKey?> TypeScopes(TypeUseDefinition? type) =>
        (type?.Nodes ?? []).Select(node => node?.Scope).Prepend(type?.ObservedScope);

    static IEnumerable<BackendScopeKey?> ObservationScopes(GenerationFact fact) => fact switch
    {
        MethodExecutionClassificationFact classification => [classification.Definition.Scope],
        MethodFactSupportFact support => support.Definition.Alternatives.Select(alternative => alternative.Scope),
        ArtifactMemberRoleSelectionFact selection => [selection.Definition?.Artifact?.Scope],
        _ => InputScopes(fact)
    };

    static IEnumerable<BackendScopeKey?> InputScopes(GenerationFact fact) => fact switch
    {
        DeclarationInputMemberTargetOmittedFact omission => [omission.Definition.Member.Scope],
        DeclarationInputMemberDeclarationFact member => [member.Definition.Member.Scope],
        DeclarationInputMemberTypeUseFact typeUse => TypeScopes(typeUse.Definition.Type).Prepend(typeUse.Definition.Member.Scope),
        EntryPointInputTransferFact transfer => [transfer.Definition.Artifact.Scope],
        MethodDeclarationExecutionFact execution => [execution.Definition?.SourceScope, execution.Definition?.TargetScope],
        _ => ExecutionScopes(fact)
    };

    static IEnumerable<BackendScopeKey?> ExecutionScopes(GenerationFact fact) => fact switch
    {
        MethodArtifactUsageFact usage => [usage.Definition.SourceScope, usage.Definition.TargetScope],
        SpecificationScenarioFact scenario => [scenario.Definition.TargetArtifact.Scope],
        SpecificationStepFact step => [step.Definition.Artifact?.Scope],
        SpecificationValueFact value => [value.Definition.Type?.Scope],
        _ => [BackendScopeFactReferences.Owner(fact)?.Scope]
    };
}
