// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation;

static class AdapterContributionAdmissionValidator
{
    public static void Validate(
        FrozenAdapterContributionInput input,
        ISourceAuthorityValidator? sourceAuthorityValidator,
        AdapterContributionAdmissionContext context)
    {
        ValidateDescriptor(input.Descriptor, context);
        ValidateProducer(input, context);
        ValidateDuplicateFactIds(input.Facts, context);
        MethodEligibilityAdmissionValidator.Validate(input.Facts, input.Descriptor.Identity.Id, sourceAuthorityValidator, context);
        TypeUseTargetOmissionAdmissionValidator.Validate(input.Facts, input.Descriptor.Identity.Id, sourceAuthorityValidator, context);
        TypeUseBindingPolicyAdmission.Validate(input.Facts, context);
        TypeUseCompatibilityProjectionAdmission.Validate(input.Facts, context);
        DeclarationInputMemberTargetOmissionAdmission.Validate(input.Facts, input.Descriptor.Identity.Id, sourceAuthorityValidator, context);
        OccurrenceOmissionDiagnosticAdmissionValidator.Validate(input.Facts, input.Descriptor.Identity.Id, sourceAuthorityValidator, context);
        DiagnosticIntentAdmissionValidator.Validate(input.Facts, input.Descriptor.Identity.Id, sourceAuthorityValidator, context);
        DiagnosticIntentAdmissionValidator.ValidateOrdinary(input.Facts, input.Diagnostics, context);
        ConceptNameYieldAdmission.Validate(input.Facts, input.Descriptor.Identity.Id, sourceAuthorityValidator, context);
        ArtifactMemberRoleSelectionAdmission.Validate(input.Facts, input.Descriptor.Identity.Id, sourceAuthorityValidator, context);

        foreach (var fact in input.Facts)
        {
            ValidateFact(input.Descriptor, fact, sourceAuthorityValidator, context);
        }

        var factIds = input.Facts.Select(fact => fact.Id.Value).ToHashSet(StringComparer.Ordinal);
        for (var index = 0; index < input.Diagnostics.Length; index++)
        {
            ContributionDiagnosticAdmission.Validate(
                (input.Descriptor.Identity.Id, factIds, sourceAuthorityValidator),
                input.Diagnostics[index],
                index,
                context);
        }
    }

    public static void ValidateSource(
        SourceReference reference,
        ISourceAuthorityValidator? sourceAuthorityValidator,
        AdapterContributionAdmissionContext context)
    {
        var (source, path, fact, subject) = reference;
        if (!SourcePathRules.IsValidSourceRange(source))
        {
            context.Add(
                AdapterContributionAdmissionDiagnosticCode.InvalidSourceRange,
                path,
                $"{path} must identify a normalized portable relative path without rooted, backslash, empty, or dot segments and an ordered positive 1-based range",
                fact,
                subject,
                source);
            return;
        }

        if (sourceAuthorityValidator is null)
        {
            context.Add(
                AdapterContributionAdmissionDiagnosticCode.SourceAuthorityRequired,
                path,
                $"Source range '{source.Path}:{source.StartLine}:{source.StartColumn}' requires a host authority validator",
                fact,
                subject,
                source);
        }
        else if (!sourceAuthorityValidator.IsAuthoritative(source))
        {
            context.Add(
                AdapterContributionAdmissionDiagnosticCode.SourceNotAuthoritative,
                path,
                $"Source range '{source.Path}:{source.StartLine}:{source.StartColumn}' is not authoritative authored source",
                fact,
                subject,
                source);
        }
    }

    public static void ValidateSubject(
        SubjectId subject,
        string path,
        FactId? fact,
        AdapterContributionAdmissionContext context)
    {
        var value = subject.Value;
        if (!SubjectUriRules.IsStableAbsoluteUri(subject))
        {
            context.Add(
                AdapterContributionAdmissionDiagnosticCode.InvalidSubject,
                path,
                $"Subject '{value}' must be a normalized absolute stable URI without whitespace, control characters, backslashes, or dot path segments",
                fact,
                subject);
        }
    }

    public static void ValidateRequiredText(
        string? value,
        string path,
        (FactId Fact, SubjectId Subject) owner,
        AdapterContributionAdmissionContext context)
    {
        var (fact, subject) = owner;
        if (!AdapterContributionText.IsRequired(value))
        {
            context.Add(
                AdapterContributionAdmissionDiagnosticCode.MissingRequiredValue,
                path,
                $"{path} is required",
                fact,
                subject);
        }
    }

    public static void ValidateArtifactKey(
        ArtifactKey key,
        string path,
        FactId fact,
        AdapterContributionAdmissionContext context)
    {
        ValidateSubject(key.Subject, $"{path}.Subject", fact, context);
        context.Enum(key.Kind, ArtifactKind.Unknown, $"{path}.Kind", fact, key.Subject);
        BackendScopeFactAdmissionValidator.ValidateKey(key.Scope, $"{path}.Scope", (fact, key.Subject), context);
        if (key.Scope is not null && key.Kind is ArtifactKind.Concept or ArtifactKind.Query)
        {
            context.Add(AdapterContributionAdmissionDiagnosticCode.InvalidKindOperand, $"{path}.Scope", "Concept and query artifacts are global in this scope provenance version", fact, key.Subject);
        }
    }

    public static void ValidateType(
        TypeReferenceDefinition type,
        string path,
        (FactId Fact, SubjectId Subject) owner,
        AdapterContributionAdmissionContext context)
    {
        var (fact, subject) = owner;
        ValidateRequiredText(type.Name, $"{path}.Name", owner, context);
        BackendScopeFactAdmissionValidator.ValidateKey(type.Scope, $"{path}.Scope", (fact, subject), context);
        if (type.Scope is not null && type.Subject is null)
        {
            context.Add(AdapterContributionAdmissionDiagnosticCode.InvalidKindOperand, $"{path}.Scope", "A target scope requires an exact target subject", fact, subject);
        }
        if (type.Subject is not null)
        {
            ValidateSubject(type.Subject, $"{path}.Subject", fact, context);
        }

        if (type.TargetArtifactKind is { } targetArtifactKind)
        {
            context.Enum(targetArtifactKind, ArtifactKind.Unknown, $"{path}.TargetArtifactKind", fact, subject);
            if (type.Subject is null)
            {
                context.Add(
                    AdapterContributionAdmissionDiagnosticCode.InvalidKindOperand,
                    $"{path}.TargetArtifactKind",
                    "A target artifact kind requires an exact target subject",
                    fact,
                    subject);
            }
        }
    }

    internal static void ValidateDescriptor(
        AdapterDescriptor descriptor,
        AdapterContributionAdmissionContext context)
    {
        ValidateDescriptorIdentity(descriptor, context);

        context.Enum(descriptor.SourceLanguage, AdapterSourceLanguage.Unknown, "Descriptor.SourceLanguage");
        context.Enum(descriptor.Category, AdapterCategory.Unknown, "Descriptor.Category");
        for (var index = 0; index < descriptor.RequiredHostCapabilities.Length; index++)
        {
            context.Enum(
                descriptor.RequiredHostCapabilities[index],
                AdapterHostCapability.Unknown,
                $"Descriptor.RequiredHostCapabilities[{index}]");
        }

        ValidateRequiredApiCapabilities(descriptor, context);

        for (var index = 0; index < descriptor.EmittedFactCapabilities.Length; index++)
        {
            context.Enum(
                descriptor.EmittedFactCapabilities[index],
                GenerationFactCapability.Unknown,
                $"Descriptor.EmittedFactCapabilities[{index}]");
        }

        ValidateGenerationVersionRange(descriptor, context);
    }

    internal static void ValidateMethodDiagnostic(
        (string AdapterId, HashSet<string> FactIds, ISourceAuthorityValidator? Authority) owner,
        GenerationDiagnostic diagnostic,
        AdapterContributionAdmissionContext context) => ContributionDiagnosticAdmission.Validate(owner, diagnostic, 0, context);

    static void ValidateDescriptorIdentity(
        AdapterDescriptor descriptor,
        AdapterContributionAdmissionContext context)
    {
        if (!IsIdentityPart(descriptor.Identity.Id) || descriptor.Identity.Id.Contains(':', StringComparison.Ordinal))
        {
            context.Add(
                AdapterContributionAdmissionDiagnosticCode.InvalidDescriptorIdentity,
                "Descriptor.Identity.Id",
                "Descriptor.Identity.Id must be normalized, contain no whitespace or control characters, and contain no ':' separator");
        }

        if (!IsIdentityPart(descriptor.Identity.Version))
        {
            context.Add(
                AdapterContributionAdmissionDiagnosticCode.InvalidDescriptorIdentity,
                "Descriptor.Identity.Version",
                "Descriptor.Identity.Version must be normalized and contain no whitespace or control characters");
        }
    }

    static void ValidateRequiredApiCapabilities(
        AdapterDescriptor descriptor,
        AdapterContributionAdmissionContext context)
    {
        for (var index = 0; index < descriptor.RequiredApiCapabilities.Length; index++)
        {
            var capability = descriptor.RequiredApiCapabilities[index];
            if (!AdapterContributionText.IsNormalized(capability.Id, false))
            {
                context.Add(
                    AdapterContributionAdmissionDiagnosticCode.InvalidApiCapability,
                    $"Descriptor.RequiredApiCapabilities[{index}]",
                    "Required API capability identities must be nonempty, normalized, and contain no whitespace or control characters");
            }
        }

        foreach (var duplicate in descriptor.RequiredApiCapabilities
                     .GroupBy(capability => capability.Id, StringComparer.Ordinal)
                     .Where(group => group.Count() > 1)
                     .OrderBy(group => group.Key, StringComparer.Ordinal))
        {
            context.Add(
                AdapterContributionAdmissionDiagnosticCode.DuplicateApiCapability,
                "Descriptor.RequiredApiCapabilities",
                $"Required API capability '{duplicate.Key}' occurs {duplicate.Count()} times");
        }
    }

    static void ValidateGenerationVersionRange(
        AdapterDescriptor descriptor,
        AdapterContributionAdmissionContext context)
    {
        var range = descriptor.CompatibleGenerationVersions;
        if (IsInvalidVersionRange(range))
        {
            context.Add(
                AdapterContributionAdmissionDiagnosticCode.InvalidGenerationVersionRange,
                "Descriptor.CompatibleGenerationVersions",
                "Descriptor.CompatibleGenerationVersions must have a minimum and an optional greater exclusive maximum");
        }
    }

    static bool IsInvalidVersionRange(GenerationVersionRange range) =>
        range.MinimumInclusive is null || IsEmptyRange(range);

    static bool IsEmptyRange(GenerationVersionRange range) =>
        range.MaximumExclusive is not null && range.MaximumExclusive <= range.MinimumInclusive;

    static void ValidateProducer(
        FrozenAdapterContributionInput input,
        AdapterContributionAdmissionContext context)
    {
        if (input.ContributionAdapter != input.Descriptor.Identity)
        {
            context.Add(
                AdapterContributionAdmissionDiagnosticCode.ContributionAdapterMismatch,
                "Contribution.Adapter",
                $"Contribution adapter '{input.ContributionAdapter.Id}@{input.ContributionAdapter.Version}' does not equal descriptor adapter '{input.Descriptor.Identity.Id}@{input.Descriptor.Identity.Version}'");
        }
    }

    static void ValidateDuplicateFactIds(
        IEnumerable<GenerationFact> facts,
        AdapterContributionAdmissionContext context)
    {
        foreach (var duplicate in facts
                     .GroupBy(fact => fact.Id.Value, StringComparer.Ordinal)
                     .Where(group => group.Count() > 1)
                     .OrderBy(group => group.Key, StringComparer.Ordinal))
        {
            var first = duplicate.First();
            context.Add(
                AdapterContributionAdmissionDiagnosticCode.DuplicateFactId,
                "Contribution.Facts",
                $"Fact identity '{duplicate.Key}' occurs {duplicate.Count()} times",
                first.Id,
                first.Subject);
        }
    }

    static void ValidateFact(
        AdapterDescriptor descriptor,
        GenerationFact fact,
        ISourceAuthorityValidator? sourceAuthorityValidator,
        AdapterContributionAdmissionContext context)
    {
        var factPath = $"Contribution.Facts[{fact.Id.Value}]";
        ValidateFactId(descriptor.Identity.Id, fact, factPath, context);
        ValidateSubject(fact.Subject, $"{factPath}.Subject", fact.Id, context);

        if (fact.Evidence.Adapter != descriptor.Identity)
        {
            context.Add(
                AdapterContributionAdmissionDiagnosticCode.EvidenceAdapterMismatch,
                $"{factPath}.Evidence.Adapter",
                $"Fact evidence adapter '{fact.Evidence.Adapter.Id}@{fact.Evidence.Adapter.Version}' does not equal descriptor adapter '{descriptor.Identity.Id}@{descriptor.Identity.Version}'",
                fact.Id,
                fact.Subject);
        }

        context.Enum(
            fact.Evidence.Strength,
            EvidenceStrength.Unknown,
            $"{factPath}.Evidence.Strength",
            fact.Id,
            fact.Subject);
        if (fact.Evidence.Source is not null)
        {
            ValidateSource(
                new SourceReference(fact.Evidence.Source, $"{factPath}.Evidence.Source", fact.Id, fact.Subject),
                sourceAuthorityValidator,
                context);
        }

        MixedSliceFallbackAdmission.Validate(fact, factPath, sourceAuthorityValidator, context);
        MixedSliceFallbackAdmission.ValidateCapability(fact, descriptor, factPath, context);
        var capability = GenerationFactCapabilityMap.For(fact);
        if (!descriptor.EmittedFactCapabilities.Contains(capability))
        {
            context.Add(
                AdapterContributionAdmissionDiagnosticCode.UndeclaredFactCapability,
                factPath,
                $"Descriptor '{descriptor.Identity.Id}' does not declare emitted fact capability '{capability}'",
                fact.Id,
                fact.Subject);
        }

        AdapterFactAdmissionValidator.Validate(fact, factPath, context);
    }

    static void ValidateFactId(
        string adapterId,
        GenerationFact fact,
        string path,
        AdapterContributionAdmissionContext context)
    {
        var value = fact.Id.Value;
        if (!AdapterContributionText.IsNormalized(value, false))
        {
            context.Add(
                AdapterContributionAdmissionDiagnosticCode.InvalidFactId,
                $"{path}.Id",
                "Fact identity must be nonempty, normalized, and contain no whitespace or control characters",
                fact.Id,
                fact.Subject);
            return;
        }

        var prefix = $"{adapterId}:";
        if (!value.StartsWith(prefix, StringComparison.Ordinal) || value.Length == prefix.Length)
        {
            context.Add(
                AdapterContributionAdmissionDiagnosticCode.UnscopedFactId,
                $"{path}.Id",
                $"Fact identity '{value}' must be scoped beneath producer '{prefix}' and is never rewritten during admission",
                fact.Id,
                fact.Subject);
        }
    }

    static bool IsIdentityPart(string? value) =>
        AdapterContributionText.IsNormalized(value, false);
}
