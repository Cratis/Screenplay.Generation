// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;

namespace Cratis.Screenplay.Generation;

/// <summary>
/// Defines the source language understood by an adapter.
/// </summary>
public enum AdapterSourceLanguage
{
    /// <summary>
    /// The source language is unknown or unsupported.
    /// </summary>
    Unknown = -1,

    /// <summary>
    /// The adapter consumes source-neutral contributions and requires no source-language host.
    /// </summary>
    SourceIndependent = 0,

    /// <summary>
    /// C# source.
    /// </summary>
    CSharp = 1
}

/// <summary>
/// Defines the semantic concern owned by an adapter.
/// </summary>
public enum AdapterCategory
{
    /// <summary>
    /// The adapter category is unknown or unsupported.
    /// </summary>
    Unknown = -1,

    /// <summary>
    /// An application framework that spans several semantic concerns.
    /// </summary>
    ApplicationFramework = 0,

    /// <summary>
    /// Event-sourcing behavior.
    /// </summary>
    EventSourcing = 1,

    /// <summary>
    /// Event storage behavior.
    /// </summary>
    EventStore = 2,

    /// <summary>
    /// Messaging behavior.
    /// </summary>
    Messaging = 3,

    /// <summary>
    /// Domain concept or strongly typed value behavior.
    /// </summary>
    Concepts = 4,

    /// <summary>
    /// Validation behavior.
    /// </summary>
    Validation = 5,

    /// <summary>
    /// Semantics established only by an explicit integration between otherwise independent APIs.
    /// </summary>
    Integration = 6,

    /// <summary>
    /// A compatibility descriptor wrapping an adapter that predates structured categories.
    /// </summary>
    Legacy = 7
}

/// <summary>
/// Defines a source-neutral host capability an adapter can require.
/// </summary>
public enum AdapterHostCapability
{
    /// <summary>
    /// The host capability is unknown or unsupported.
    /// </summary>
    Unknown = -1,

    /// <summary>
    /// Access to authoritative authored source.
    /// </summary>
    AuthoredSource = 0,

    /// <summary>
    /// Access to stable locations within authoritative authored source.
    /// </summary>
    StableSourceLocations = 1,

    /// <summary>
    /// Access to source-language semantic analysis.
    /// </summary>
    SemanticAnalysis = 2,

    /// <summary>
    /// Access to the selected project's referenced source projects.
    /// </summary>
    ProjectReferences = 3
}

/// <summary>
/// Defines one existing neutral fact family an adapter can emit.
/// </summary>
public enum GenerationFactCapability
{
    /// <summary>
    /// The emitted fact capability is unknown or unsupported.
    /// </summary>
    Unknown = -1,

    /// <summary>
    /// <see cref="ArtifactFact"/> facts.
    /// </summary>
    Artifact = 0,

    /// <summary>
    /// <see cref="ArtifactPlacementFact"/> facts.
    /// </summary>
    ArtifactPlacement = 1,

    /// <summary>
    /// <see cref="RelationshipFact"/> facts.
    /// </summary>
    Relationship = 2,

    /// <summary>
    /// <see cref="ConceptRepresentationFact"/> facts.
    /// </summary>
    ConceptRepresentation = 3,

    /// <summary>
    /// <see cref="ConceptAttributeFact"/> facts.
    /// </summary>
    ConceptAttribute = 4,

    /// <summary>
    /// <see cref="ConceptValidationRuleFact"/> facts.
    /// </summary>
    ConceptValidationRule = 5,

    /// <summary>
    /// <see cref="SpecificationScenarioFact"/> facts.
    /// </summary>
    SpecificationScenario = 6,

    /// <summary>
    /// <see cref="SpecificationStepFact"/> facts.
    /// </summary>
    SpecificationStep = 7,

    /// <summary>
    /// <see cref="SpecificationValueFact"/> facts.
    /// </summary>
    SpecificationValue = 8,

    /// <summary>
    /// <see cref="ArtifactDeclarationFact"/> facts.
    /// </summary>
    ArtifactDeclaration = 9,

    /// <summary>
    /// <see cref="ArtifactMemberDeclarationFact"/> facts.
    /// </summary>
    ArtifactMemberDeclaration = 10,

    /// <summary>
    /// <see cref="ArtifactMemberTypeUseFact"/> facts.
    /// </summary>
    ArtifactMemberTypeUse = 11,

    /// <summary>
    /// <see cref="TypeUseBindingFact"/> facts.
    /// </summary>
    TypeUseBinding = 12,

    /// <summary>
    /// <see cref="ArtifactMemberRoleFact"/> facts.
    /// </summary>
    ArtifactMemberRole = 13,

    /// <summary><see cref="ArtifactUsageDeclarationFact"/> facts.</summary>
    ArtifactUsageDeclaration = 14,

    /// <summary><see cref="MethodArtifactUsageFact"/> facts.</summary>
    MethodArtifactUsage = 15,

    /// <summary><see cref="EntryPointFact"/> facts.</summary>
    EntryPoint = 16,

    /// <summary><see cref="BackendScopeFact"/> facts.</summary>
    BackendScope = 17,

    /// <summary><see cref="MethodExecutionClassificationFact"/> facts.</summary>
    MethodExecutionClassification = 18,

    /// <summary><see cref="MethodFactSupportFact"/> facts.</summary>
    MethodFactSupport = 19,

    /// <summary><see cref="DeclarationInputMemberDeclarationFact"/> facts.</summary>
    DeclarationInputMemberDeclaration = 20,

    /// <summary><see cref="DeclarationInputMemberTypeUseFact"/> facts.</summary>
    DeclarationInputMemberTypeUse = 21,

    /// <summary><see cref="EntryPointInputTransferFact"/> facts.</summary>
    EntryPointInputTransfer = 22,

    /// <summary><see cref="TypeUseTargetOmittedFact"/> facts.</summary>
    TypeUseTargetOmitted = 23,

    /// <summary><see cref="ArtifactSourcePlacementCandidateFact"/> facts.</summary>
    ArtifactSourcePlacementCandidate = 26,

    /// <summary>Explicit mixed-kind slice fallback metadata on placement facts or candidates.</summary>
    MixedSlicePlacementFallback = 27,

    /// <summary><see cref="MethodDiagnosticProjectionFact"/> opt-in diagnostic projection intents.</summary>
    MethodDiagnosticProjection = 28,

    /// <summary><see cref="OccurrenceOmissionDiagnosticFact"/> opt-in per-occurrence omission candidates.</summary>
    OccurrenceOmissionDiagnostic = 29,

    /// <summary><see cref="TypeUseBindingPolicyFact"/> facts.</summary>
    TypeUseBindingPolicy = 30,

    /// <summary><see cref="TypeUseCompatibilityProjectionFact"/> opt-in versioned printable views.</summary>
    TypeUseCompatibilityProjection = 31,

    /// <summary><see cref="DeclarationInputMemberTargetOmittedFact"/> facts.</summary>
    DeclarationInputMemberTargetOmitted = 32,

    /// <summary><see cref="ArtifactMemberRoleSelectionFact"/> ordered exclusive member-role alternatives.</summary>
    ArtifactMemberRoleSelection = 33,

    /// <summary><see cref="MethodDeclarationExecutionFact"/> input-only declaration execution observations.</summary>
    MethodDeclarationExecution = 34,

    /// <summary><see cref="ValidatorDeclarationFact"/> facts.</summary>
    ValidatorDeclaration = 35,

    /// <summary><see cref="ValidatorApplicabilityFact"/> facts.</summary>
    ValidatorApplicability = 36,

    /// <summary><see cref="ValidationActivationFact"/> facts.</summary>
    ValidationActivation = 37,

    /// <summary><see cref="ProductionMappingFact"/> facts.</summary>
    ProductionMapping = 38
}

/// <summary>
/// Identifies one source-neutral API capability that an adapter requires and its probe can prove.
/// </summary>
public sealed record AdapterApiCapability
{
    /// <summary>
    /// Gets the stable normalized capability identity.
    /// </summary>
    public required string Id { get; init; }
}

/// <summary>
/// Describes the inclusive and exclusive Generation package versions supported by an adapter.
/// </summary>
/// <remarks>
/// This range is distinct from <see cref="AdapterIdentity.Version"/>, which identifies the adapter implementation
/// that produced a contribution. A missing upper bound intentionally means that no upper bound is declared.
/// </remarks>
public sealed record GenerationVersionRange
{
    /// <summary>
    /// Gets a range that accepts every nonnegative Generation version.
    /// </summary>
    public static GenerationVersionRange Any { get; } = new();

    /// <summary>
    /// Gets the minimum supported Generation version, inclusive.
    /// </summary>
    public Version MinimumInclusive { get; init; } = new(0, 0);

    /// <summary>
    /// Gets the maximum supported Generation version, exclusive, or <see langword="null"/> when unbounded.
    /// </summary>
    public Version? MaximumExclusive { get; init; }
}

/// <summary>
/// Describes one trusted adapter independently from any source-language runner.
/// </summary>
public sealed record AdapterDescriptor
{
    /// <summary>
    /// Gets the stable adapter identity and implementation version.
    /// </summary>
    public required AdapterIdentity Identity { get; init; }

    /// <summary>
    /// Gets the source language understood by the adapter.
    /// </summary>
    public required AdapterSourceLanguage SourceLanguage { get; init; }

    /// <summary>
    /// Gets the semantic concern owned by the adapter.
    /// </summary>
    public required AdapterCategory Category { get; init; }

    /// <summary>
    /// Gets the supported Generation package versions.
    /// </summary>
    public GenerationVersionRange CompatibleGenerationVersions { get; init; } = GenerationVersionRange.Any;

    /// <summary>
    /// Gets the source-neutral host capabilities required before the adapter can execute.
    /// </summary>
    public ImmutableArray<AdapterHostCapability> RequiredHostCapabilities { get; init; } = [];

    /// <summary>
    /// Gets the source-neutral API capabilities that an applicable probe must prove before execution.
    /// </summary>
    public ImmutableArray<AdapterApiCapability> RequiredApiCapabilities { get; init; } = [];

    /// <summary>
    /// Gets the neutral fact families the adapter is allowed to emit.
    /// </summary>
    public ImmutableArray<GenerationFactCapability> EmittedFactCapabilities { get; init; } = [];
}
