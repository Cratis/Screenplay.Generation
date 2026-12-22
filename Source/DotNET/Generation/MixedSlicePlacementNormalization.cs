// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation;

/// <summary>Retains an exact placement's two-stage rename and attributable base evidence.</summary>
public sealed record PlacementNormalizationRecord
{
    /// <summary>Gets the exact artifact role and backend scope.</summary>
    public required ArtifactKey Artifact { get; init; }

    /// <summary>Gets the source-derived placement before normalization.</summary>
    public required ArtifactPlacement Original { get; init; }

    /// <summary>Gets the placement after applying the explicit artifact fallback.</summary>
    public required ArtifactPlacement AfterArtifact { get; init; }

    /// <summary>Gets the final effective placement after the optional kind suffix.</summary>
    public required ArtifactPlacement Final { get; init; }

    /// <summary>Gets the attributable explicit fallback.</summary>
    public required MixedSlicePlacementFallbackDefinition Fallback { get; init; }

    /// <summary>Gets canonical admitted base fact identities.</summary>
    public IReadOnlyList<FactId> Inputs { get; init; } = [];

    /// <summary>Gets original evidence, including fallback evidence.</summary>
    public IReadOnlyList<Evidence> Evidence { get; init; } = [];
}

static class MixedSlicePlacementNormalization
{
    public static Result Apply(
        ResolvedArtifactPlacement[] placements,
        ResolvedArtifact[] artifacts,
        IReadOnlySet<ArtifactKey> omitted,
        GenerationFact[] facts,
        List<GenerationDiagnostic> diagnostics)
    {
        var validArtifacts = artifacts.Where(artifact => !artifact.IsConflicted).Select(artifact => artifact.Key).ToHashSet();
        var entries = placements.Where(placement => !placement.IsConflicted && validArtifacts.Contains(placement.Artifact))
            .Select(Entry.From).Where(entry => IsKnownKind(entry.Final.SliceKind)).ToArray();
        var participants = entries.Where(entry => !omitted.Contains(entry.Resolved.Artifact)).ToArray();
        var originalGroups = MixedGroups(participants).Where(group => group.Any(entry => entry.Fallback is not null)).ToArray();
        var opted = originalGroups.SelectMany(group => group).Where(entry => entry.Fallback is not null).Select(entry => entry.Resolved.Artifact).ToHashSet();
        var afterArtifact = participants.Select(entry => opted.Contains(entry.Resolved.Artifact) ? entry.AtArtifactFallback() : entry).ToArray();
        var secondGroups = MixedGroups(afterArtifact);
        var stillMixed = secondGroups.SelectMany(group => group).Select(entry => entry.Resolved.Artifact).Where(opted.Contains).ToHashSet();
        var final = afterArtifact.Select(entry => stillMixed.Contains(entry.Resolved.Artifact) ? entry.WithKindSuffix() : entry).ToArray();
        var changed = final.Where(HasMoved).ToDictionary(entry => entry.Resolved.Artifact);
        var groups = originalGroups.Concat(secondGroups).ToArray();
        var records = changed.Values.Select(entry => Record(entry, Related(entry, groups), facts)).ToList();
        foreach (var group in originalGroups) diagnostics.Add(Diagnostic(group, facts, GenerationDiagnosticCodes.MixedSliceKindsSplit, "Applied explicit artifact fallback and, only where still mixed, known-kind suffix stages"));
        foreach (var group in MixedGroups(final).Where(group => group.Any(entry => changed.ContainsKey(entry.Resolved.Artifact)))) diagnostics.Add(Diagnostic(group, facts, GenerationDiagnosticCodes.ConflictingMixedSliceSplit, "Mixed slice collision remains after exactly two stages"));

        // Followers use the written artifacts' stages, but never affect their moves, records or diagnostics.
        foreach (var move in FollowOmitted(entries.Where(entry => omitted.Contains(entry.Resolved.Artifact)), originalGroups, participants, afterArtifact))
        {
            changed.Add(move.Entry.Resolved.Artifact, move.Entry);
            records.Add(Record(move.Entry, move.Related, facts));
        }

        return new(
            [.. placements.Select(placement => changed.TryGetValue(placement.Artifact, out var entry) ? placement with { Variants = [.. placement.Variants.Select(entry.NormalizeVariant)] } : placement)],
            [.. records.OrderBy(record => Structural.ArtifactKey(record.Artifact), StringComparer.Ordinal)]);
    }

    static IEnumerable<PassiveMove> FollowOmitted(IEnumerable<Entry> omitted, Entry[][] originalGroups, Entry[] participants, Entry[] afterArtifact)
    {
        if (originalGroups.Length == 0) yield break;

        var splits = originalGroups.Select(group => GroupKey(group[0].Original)).ToHashSet(StringComparer.Ordinal);
        var originalBySlice = participants.ToLookup(entry => GroupKey(entry.Original), StringComparer.Ordinal);
        var afterArtifactBySlice = afterArtifact.ToLookup(entry => GroupKey(entry.Final), StringComparer.Ordinal);
        foreach (var entry in omitted)
        {
            var origin = GroupKey(entry.Original);
            var original = originalBySlice[origin];
            if (entry.Fallback?.Slice is not { } fallback || fallback == entry.Original.Slice || !splits.Contains(origin) || !original.Any(other => Collides(entry, other))) continue;

            var first = entry.AtArtifactFallback();
            var destination = afterArtifactBySlice[GroupKey(first.Final)];
            var followsKind = destination.Any(other => Collides(first, other));
            var final = followsKind ? first.WithKindSuffix() : first;
            if (!HasMoved(final)) continue;

            var related = MixedMembers(original.Append(entry));
            if (followsKind) related = related.Concat(MixedMembers(destination.Append(first)));
            yield return new(final, related);
        }
    }

    // A slice in .play has no backend scope, so members of different scopes share one slice, just as when lowering groups them.
    static string GroupKey(ArtifactPlacement placement) => Structural.SemanticKey("slice-group", placement.Module, Structural.SemanticKey("features", [.. SliceLowering.FeaturesOf(placement)]), placement.Slice);

    static Entry[][] MixedGroups(Entry[] entries) =>
    [
        .. entries.GroupBy(entry => GroupKey(entry.Final), StringComparer.Ordinal)
            .OrderBy(group => group.Key, StringComparer.Ordinal)
            .Select(group => MixedMembers(group).ToArray())
            .Where(group => group.Length > 0)
    ];

    static IEnumerable<Entry> MixedMembers(IEnumerable<Entry> entries) => entries.Where(entry => entries.Any(other => Collides(entry, other)));

    // A kind that cannot be written to a slice only affects members of its own scope.
    static bool Collides(Entry entry, Entry other) =>
        entry.Final.SliceKind != other.Final.SliceKind &&
        (entry.Resolved.Artifact.Scope == other.Resolved.Artifact.Scope ||
         (LoweringSupport.CanLower(entry.Resolved.Artifact.Kind) && LoweringSupport.CanLower(other.Resolved.Artifact.Kind)));

    static bool IsKnownKind(GenerationSliceKind kind) => kind is GenerationSliceKind.StateChange or GenerationSliceKind.StateView or GenerationSliceKind.Automation or GenerationSliceKind.Translate;

    static string KindToken(GenerationSliceKind kind) => kind switch
    {
        GenerationSliceKind.StateChange => "StateChange",
        GenerationSliceKind.StateView => "StateView",
        GenerationSliceKind.Automation => "Automation",
        GenerationSliceKind.Translate => "Translate",
        _ => string.Empty
    };

    static bool HasMoved(Entry entry) => Structural.Placement(entry.Original) != Structural.Placement(entry.Final);

    static IEnumerable<Entry> Related(Entry entry, Entry[][] groups) =>
        groups.Where(group => group.Any(member => member.Resolved.Artifact == entry.Resolved.Artifact)).SelectMany(group => group);

    static PlacementNormalizationRecord Record(Entry entry, IEnumerable<Entry> related, GenerationFact[] facts)
    {
        var inputs = SupportingFacts(related, facts);
        return new()
        {
            Artifact = entry.Resolved.Artifact,
            Original = entry.Original,
            AfterArtifact = entry.AfterArtifact,
            Final = entry.Final,
            Fallback = MixedSliceFallbackStructure.Copy(entry.Fallback)!,
            Inputs = [.. inputs.Select(fact => fact.Id)],
            Evidence = [.. inputs.Select(fact => fact.Evidence)
                .Concat(inputs.OfType<ArtifactPlacementFact>().Select(fact => fact.MixedSliceFallback?.Evidence).OfType<Evidence>())
                .DistinctBy(Structural.Evidence).OrderBy(Structural.Evidence, StringComparer.Ordinal)]
        };
    }

    static GenerationDiagnostic Diagnostic(IEnumerable<Entry> group, GenerationFact[] facts, string code, string message)
    {
        var entries = group.OrderBy(entry => Structural.ArtifactKey(entry.Resolved.Artifact), StringComparer.Ordinal).ToArray();
        var inputs = SupportingFacts(entries, facts);
        var placement = entries[0].Final;
        var kinds = entries.Select(entry => KindToken(entry.Final.SliceKind)).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal);
        return new()
        {
            Code = code,
            Severity = code == GenerationDiagnosticCodes.MixedSliceKindsSplit ? GenerationDiagnosticSeverity.Warning : GenerationDiagnosticSeverity.Error,
            Outcome = GenerationDiagnosticOutcome.Conflict,
            Message = $"{message}: '{placement.Module}/{string.Join('/', placement.Features)}/{placement.Slice}' ({string.Join(", ", kinds)})",
            Subject = entries[0].Resolved.Artifact.Subject,
            Source = inputs.FirstOrDefault(fact => fact.Evidence.Source is not null)?.Evidence.Source,
            Facts = [.. inputs.Select(fact => fact.Id)]
        };
    }

    static GenerationFact[] SupportingFacts(IEnumerable<Entry> entries, GenerationFact[] facts)
    {
        var keys = entries.Select(entry => entry.Resolved.Artifact).ToHashSet();
        return SourcePlacementCandidateDerivation.CanonicalInputs(facts.Where(fact => fact switch
        {
            ArtifactPlacementFact placement => keys.Contains(placement.Artifact),
            ArtifactFact artifact => keys.Contains(artifact.Definition.Key),
            ArtifactDeclarationFact declaration => keys.Contains(declaration.Definition.Artifact),
            _ => false
        }));
    }

    internal sealed record Result(ResolvedArtifactPlacement[] Placements, PlacementNormalizationRecord[] Records);

    sealed record Entry(ResolvedArtifactPlacement Resolved, ArtifactPlacement AfterArtifact, ArtifactPlacement Final)
    {
        public ResolvedArtifactPlacementVariant Variant => Resolved.EffectiveVariants[0];
        public ArtifactPlacement Original => Variant.Placement;
        public MixedSlicePlacementFallbackDefinition? Fallback => Variant.MixedSliceFallback;
        public static Entry From(ResolvedArtifactPlacement placement) => new(placement, placement.EffectiveVariants[0].Placement, placement.EffectiveVariants[0].Placement);
        public ResolvedArtifactPlacementVariant NormalizeVariant(ResolvedArtifactPlacementVariant variant) => variant.Strength == Variant.Strength ? variant with { Placement = Final } : variant;

        public Entry AtArtifactFallback()
        {
            var placement = Final with { Slice = Fallback!.Slice ?? Final.Slice };
            return this with { AfterArtifact = placement, Final = placement };
        }

        public Entry WithKindSuffix() => this with { Final = Final with { Slice = Final.Slice + KindToken(Final.SliceKind) } };
    }

    sealed record PassiveMove(Entry Entry, IEnumerable<Entry> Related);
}
