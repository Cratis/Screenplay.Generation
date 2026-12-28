// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation;

/// <summary>
/// Defines stable diagnostics produced by the framework-neutral generation pipeline.
/// </summary>
public static class GenerationDiagnosticCodes
{
    /// <summary>Diagnostic intent metadata is invalid; no adapter payload was emitted.</summary>
    public const string InvalidDiagnosticIntent = "GEN0080";

    /// <summary>No compatible exact entry-point mapping exists for a diagnostic intent.</summary>
    public const string MissingDiagnosticEntryPoint = "GEN0081";

    /// <summary>Several distinct compatible exact entry-point mappings exist for a diagnostic intent.</summary>
    public const string AmbiguousDiagnosticEntryPoint = "GEN0082";

    /// <summary>Occurrence omission candidate metadata or local support is invalid.</summary>
    public const string InvalidOccurrenceOmissionDiagnostic = "GEN0083";

    /// <summary>One omission family and occurrence have incompatible semantic payloads.</summary>
    public const string ConflictingOccurrenceOmissionDiagnostic = "GEN0084";

    /// <summary>Entry-point input transfer lacks exact declaration, type, or precedence proof.</summary>
    public const string InvalidEntryPointInputTransfer = "GEN0069";

    /// <summary>Method eligibility metadata is invalid and its dependent behavior was omitted.</summary>
    public const string InvalidMethodFactEligibility = "GEN0067";

    /// <summary>Exact execution classifications conflict for one backend occurrence.</summary>
    public const string ConflictingMethodExecutionClassification = "GEN0068";

    /// <summary>
    /// Two adapters or source locations asserted incompatible definitions for the same artifact.
    /// </summary>
    public const string ConflictingArtifact = "GEN0001";

    /// <summary>
    /// Two assertions reuse one fact identity for different semantic facts.
    /// </summary>
    public const string ConflictingFactIdentity = "GEN0003";

    /// <summary>
    /// A recognized artifact cannot yet be represented by the Screenplay lowerer.
    /// </summary>
    public const string UnsupportedArtifact = "GEN0004";

    /// <summary>
    /// The generated Screenplay document did not compile.
    /// </summary>
    public const string DocumentDidNotCompile = "GEN0005";

    /// <summary>
    /// Two adapters or source locations asserted incompatible definitions for the same relationship.
    /// </summary>
    public const string ConflictingRelationship = "GEN0006";

    /// <summary>
    /// Artifacts assigned incompatible slice kinds to the same module, feature, and slice name.
    /// </summary>
    public const string ConflictingSliceKind = "GEN0007";

    /// <summary>
    /// Two adapters or source locations assigned incompatible placements to the same artifact role.
    /// </summary>
    public const string ConflictingPlacement = "GEN0008";

    /// <summary>
    /// A recognized artifact lacks relationships required to represent it faithfully.
    /// </summary>
    public const string IncompleteArtifact = "GEN0009";

    /// <summary>
    /// The generated document changed after compile and canonical reprint.
    /// </summary>
    public const string UnstableRoundTrip = "GEN0010";

    /// <summary>
    /// Incompatible representations were asserted for one concept subject.
    /// </summary>
    public const string ConflictingConceptRepresentation = "GEN0011";

    /// <summary>
    /// A concept artifact has no proven representation and cannot be emitted.
    /// </summary>
    public const string MissingConceptRepresentation = "GEN0012";

    /// <summary>
    /// A concept representation is internally invalid or unsupported by Screenplay.
    /// </summary>
    public const string UnsupportedConceptRepresentation = "GEN0013";

    /// <summary>
    /// Distinct concept subjects require the same Screenplay declaration name.
    /// </summary>
    public const string ConflictingConceptName = "GEN0015";

    /// <summary>
    /// A subject-aware type reference targets a concept that could not be emitted.
    /// </summary>
    public const string MissingConceptReference = "GEN0016";

    /// <summary>
    /// A concept fact's subject does not match the concept subject in its definition.
    /// </summary>
    public const string InvalidConceptFact = "GEN0017";

    /// <summary>
    /// Incompatible definitions were asserted for one named concept attribute.
    /// </summary>
    public const string ConflictingConceptAttribute = "GEN0018";

    /// <summary>
    /// A concept attribute cannot be represented safely by Screenplay.
    /// </summary>
    public const string UnsupportedConceptAttribute = "GEN0019";

    /// <summary>
    /// Incompatible definitions were asserted for one concept validation rule identity.
    /// </summary>
    public const string ConflictingConceptValidationRule = "GEN0020";

    /// <summary>
    /// A concept validation rule cannot be represented safely by Screenplay.
    /// </summary>
    public const string UnsupportedConceptValidationRule = "GEN0021";

    /// <summary>
    /// An artifact fact or placement uses an unknown or undefined artifact kind.
    /// </summary>
    public const string UnsupportedArtifactKind = "GEN0022";

    /// <summary>
    /// An artifact placement uses an unknown or undefined slice kind.
    /// </summary>
    public const string UnsupportedSliceKind = "GEN0023";

    /// <summary>
    /// A relationship fact uses an unknown or undefined relationship kind.
    /// </summary>
    public const string UnsupportedRelationshipKind = "GEN0024";

    /// <summary>
    /// A concept representation fact uses an unknown or undefined representation kind.
    /// </summary>
    public const string UnsupportedConceptRepresentationKind = "GEN0025";

    /// <summary>
    /// A concept representation fact uses an unknown or undefined primitive kind.
    /// </summary>
    public const string UnsupportedPrimitiveKind = "GEN0026";

    /// <summary>
    /// A concept attribute fact uses an unknown or undefined attribute kind.
    /// </summary>
    public const string UnsupportedConceptAttributeKind = "GEN0027";

    /// <summary>
    /// A concept validation fact uses an unknown or undefined validation rule kind.
    /// </summary>
    public const string UnsupportedConceptValidationRuleKind = "GEN0028";

    /// <summary>
    /// A fact uses an unknown or undefined evidence strength.
    /// </summary>
    public const string UnsupportedEvidenceStrength = "GEN0029";

    /// <summary>
    /// A specification step fact uses an unknown or undefined authored phase.
    /// </summary>
    public const string UnsupportedSpecificationStepPhase = "GEN0030";

    /// <summary>
    /// A specification step fact uses an unknown or undefined behavior kind.
    /// </summary>
    public const string UnsupportedSpecificationStepKind = "GEN0031";

    /// <summary>
    /// A specification value fact uses an unknown or undefined value kind.
    /// </summary>
    public const string UnsupportedSpecificationValueKind = "GEN0032";

    /// <summary>
    /// Incompatible definitions were asserted for one specification scenario.
    /// </summary>
    public const string ConflictingSpecificationScenario = "GEN0033";

    /// <summary>
    /// Incompatible definitions were asserted for one ordered specification step.
    /// </summary>
    public const string ConflictingSpecificationStep = "GEN0034";

    /// <summary>
    /// Incompatible definitions were asserted for one specification value path.
    /// </summary>
    public const string ConflictingSpecificationValue = "GEN0035";

    /// <summary>
    /// A specification scenario, step, or value fact is internally invalid.
    /// </summary>
    public const string InvalidSpecificationFact = "GEN0036";

    /// <summary>
    /// A specification scenario cannot be admitted atomically because required steps, values, artifacts, or placements are missing or conflicted.
    /// </summary>
    public const string IncompleteSpecificationScenario = "GEN0037";

    /// <summary>
    /// A complete neutral specification uses behavior the current Screenplay syntax cannot represent exactly.
    /// </summary>
    public const string UnsupportedSpecificationLowering = "GEN0038";

    /// <summary>
    /// A recognized relationship did not contribute to emitted Screenplay syntax.
    /// </summary>
    public const string UnsupportedRelationship = "GEN0039";

    /// <summary>
    /// An admitted fact was omitted without a more specific pipeline diagnostic.
    /// </summary>
    public const string OmittedGenerationFact = "GEN0040";

    /// <summary>
    /// An admitted fact could not be classified by the generation pipeline.
    /// </summary>
    public const string UnclassifiedGenerationFact = "GEN0041";

    /// <summary>
    /// An admitted fact participated in a conflict without a more specific pipeline diagnostic.
    /// </summary>
    public const string ConflictingGenerationFact = "GEN0042";

    /// <summary>
    /// A member type use names an artifact owner that was not declared in the fixed base snapshot.
    /// </summary>
    public const string MissingTypeUseOwner = "GEN0043";

    /// <summary>
    /// A member type use names a member that was not declared in the fixed base snapshot.
    /// </summary>
    public const string MissingTypeUseMember = "GEN0044";

    /// <summary>
    /// An observed exact type subject has no declared artifact target in the fixed base snapshot.
    /// </summary>
    public const string MissingTypeUseTarget = "GEN0045";

    /// <summary>
    /// Incompatible exact type uses were asserted for one artifact member.
    /// </summary>
    public const string ConflictingMemberTypeUse = "GEN0046";

    /// <summary>
    /// An exact observed type subject resolves to incompatible artifact targets.
    /// </summary>
    public const string ConflictingTypeUseTarget = "GEN0047";

    /// <summary>
    /// Incompatible artifact declarations prevent an exact type-use binding.
    /// </summary>
    public const string ConflictingTypeUseDeclaration = "GEN0048";

    /// <summary>
    /// An exact type-use shape cannot be represented without semantic loss.
    /// </summary>
    public const string UnsupportedTypeUseShape = "GEN0049";

    /// <summary>
    /// Incompatible declarations or roles were asserted for one artifact member.
    /// </summary>
    public const string ConflictingArtifactMember = "GEN0050";

    /// <summary>
    /// An artifact member lacks the declaration or exact type use required for safe lowering.
    /// </summary>
    public const string IncompleteArtifactMember = "GEN0051";

    /// <summary>
    /// A member type use contains an unknown or undefined shape node.
    /// </summary>
    public const string UnsupportedTypeUseShapeKind = "GEN0052";

    /// <summary>
    /// A member role fact contains an unknown or undefined role.
    /// </summary>
    public const string UnsupportedArtifactMemberRoleKind = "GEN0053";

    /// <summary>
    /// A granular fact's asserted subject does not equal its nested artifact owner.
    /// </summary>
    public const string InvalidGranularFactOwnership = "GEN0054";

    /// <summary>
    /// A type-use binding targets an artifact role that was not declared for the exact subject.
    /// </summary>
    public const string MissingTypeUseBindingTarget = "GEN0055";

    /// <summary>An entry point or executed declaration lacks an exact artifact mapping.</summary>
    public const string MissingArtifactUsageMapping = "GEN0056";

    /// <summary>Incompatible exact entry-point, usage, or artifact mappings prevent a join.</summary>
    public const string ConflictingArtifactUsageMapping = "GEN0057";

    /// <summary>The built-in usage join does not support the asserted relationship role.</summary>
    public const string UnsupportedArtifactUsageRole = "GEN0058";

    /// <summary>A referenced exact backend scope has no declaration.</summary>
    public const string UnknownBackendScope = "GEN0059";

    /// <summary>Metadata assertions disagree for one exact backend scope.</summary>
    public const string ConflictingBackendScope = "GEN0060";

    /// <summary>An unqualified reference could select several scoped occurrences.</summary>
    public const string AmbiguousBackendScopeOwnership = "GEN0061";

    /// <summary>Scope provenance is retained but current Screenplay cannot express backend ownership.</summary>
    public const string BackendScopeNotSupported = "GEN0062";

    /// <summary>Several stored occurrences would collapse into one current Screenplay declaration.</summary>
    public const string BackendScopeOutputCollision = "GEN0063";

    /// <summary>A scope selector or ownership assertion is invalid.</summary>
    public const string InvalidBackendScopeUsage = "GEN0064";

    /// <summary>Generation does not admit the requested ESM version or processing surface.</summary>
    public const string EsmProcessingNotAdmitted = "GEN0065";

    /// <summary>The input does not satisfy the strict canonical ESM contract.</summary>
    public const string InvalidCanonicalEsm = "GEN0066";

    /// <summary>A binding policy does not match a producer-owned type use or the supported concept-only policy.</summary>
    public const string InvalidTypeUseBindingPolicy = "GEN0085";

    /// <summary>A type-use compatibility projection has an unsupported profile or invalid local source-node view.</summary>
    public const string InvalidTypeUseCompatibilityProjection = "GEN0090";

    /// <summary>A source-owner candidate is invalid or lacks independent ownership proof.</summary>
    public const string InvalidSourceOwnerCandidate = "GEN0075";

    /// <summary>Equally strong source-owner selection inputs conflict.</summary>
    public const string ConflictingSourceOwnerCandidates = "GEN0076";

    /// <summary>The host did not supply the required fixed source mapper.</summary>
    public const string SourcePlacementResolverUnavailable = "GEN0077";

    /// <summary>An opted-in mixed-kind source group was split into effective slice names.</summary>
    public const string MixedSliceKindsSplit = "GEN0079";

    /// <summary>A split name still collides incompatibly after exactly two normalization stages.</summary>
    public const string ConflictingMixedSliceSplit = "GEN0078";

    /// <summary>A declaration input target omission does not match its producer-owned type use or warning.</summary>
    public const string InvalidDeclarationInputMemberTargetOmission = "GEN0095";

    /// <summary>An exclusive role-selection alternative has invalid metadata or local dependencies.</summary>
    public const string InvalidArtifactMemberRoleSelection = "GEN0096";

    /// <summary>An exclusive role selection has ambiguous ranks or mixes grouped and ungrouped assertions.</summary>
    public const string ConflictingArtifactMemberRoleSelection = "GEN0097";

    /// <summary>Distinct composite type subjects, or a composite and a concept or primitive, require the same Screenplay declaration name.</summary>
    public const string ConflictingCompositeTypeName = "GEN0098";

    /// <summary>Composite type declarations reference each other in a cycle that Screenplay generation does not lower.</summary>
    public const string CyclicCompositeType = "GEN0099";

    /// <summary>A specification step carries an event source on a phase or step kind that cannot carry one, or with a kind or scalar Screenplay cannot represent.</summary>
    public const string UnsupportedSpecificationEventSource = "GEN0100";

    /// <summary>A validator rule or its activation scope cannot be represented in Screenplay.</summary>
    public const string UnsupportedValidatorApplicationRule = "GEN0101";

    /// <summary>Validator declarations disagree on the definition of a rule identity.</summary>
    public const string ConflictingValidatorRule = "GEN0102";

    /// <summary>An adapter attempted to emit a centrally derived validator application.</summary>
    public const string AdapterEmittedValidatorApplication = "GEN0103";

    /// <summary>A specification value cannot be represented exactly in Screenplay.</summary>
    public const string UnsupportedSpecificationValue = "GEN0104";

    /// <summary>A report value is not normalized, uses a host identity or is not a portable relative path.</summary>
    public const string UnsafeReportValue = "GEN0105";

    /// <summary>Facts or rules have duplicate identities that a generation report cannot represent.</summary>
    public const string DuplicateReportIdentity = "GEN0106";

    /// <summary>A generation report link has no unique target or a direct fact has no contributing adapter.</summary>
    public const string UnresolvedReportLink = "GEN0107";

    /// <summary>A generation report value cannot be classified or does not have the required shape.</summary>
    public const string UnclassifiedReportValue = "GEN0108";

    /// <summary>A required property of a produced event has no proven mapping.</summary>
    public const string MissingEventPropertyMapping = "GEN0109";

    /// <summary>A contributed event property mapping cannot be written and was left out.</summary>
    public const string UnusableEventPropertyMapping = "GEN0110";

    /// <summary>Mapping facts for one production state different mappings.</summary>
    public const string ConflictingProductionMapping = "GEN0111";

    /// <summary>The report input does not say what happened to a fact.</summary>
    public const string UnexplainedReportFact = "GEN0112";
}
