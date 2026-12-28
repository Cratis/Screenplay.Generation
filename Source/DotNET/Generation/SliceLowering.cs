// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Screenplay.Syntax;
using static Cratis.Screenplay.Generation.LoweringSupport;

namespace Cratis.Screenplay.Generation;

/// <summary>
/// Lowers placed artifacts into modules, features and slices.
/// </summary>
internal static class SliceLowering
{
    public static ModuleSyntax BuildModule(string name, IEnumerable<PlacedArtifact> artifacts, LoweringContext context)
    {
        var root = new FeatureNode(string.Empty);
        foreach (var artifact in artifacts)
        {
            var feature = root;
            foreach (var namePart in FeaturesOf(artifact.Placement))
            {
                feature = feature.Feature(namePart);
            }

            feature.Add(artifact);
        }

        return new(name, [], [.. root.Children.Values.Select(_ => _.Build(context))], Generated);
    }

    public static IEnumerable<PlacedArtifact> ArtifactsInEmittedSlices(IReadOnlyList<PlacedArtifact> artifacts) =>
        artifacts.GroupBy(_ => (_.Placement.Module, Feature: Structural.SemanticKey("features", [.. FeaturesOf(_.Placement)]), _.Placement.Slice))
            .Where(group => KindProblem(group.Key.Slice, SliceKinds(group)) is null)
            .SelectMany(group => group);

    public static IEnumerable<ArtifactDefinition> TypeReferenceOwners(IReadOnlyList<PlacedArtifact> artifacts, LoweringContext context) =>
        ArtifactsInEmittedSlices(artifacts)
            .Select(_ => _.Definition)
            .Where(_ => _.Key.Kind switch
            {
                ArtifactKind.Command or ArtifactKind.Event or ArtifactKind.ReadModel => true,
                ArtifactKind.Query => ArtifactLowering.QueryReturnType(context.RelationshipsFrom(_.Key, RelationshipKind.Returns), context) is not null,
                _ => false
            });

    internal static IReadOnlyList<string> FeaturesOf(ArtifactPlacement placement) =>
        placement.Features.Count == 0 ? ["General"] : placement.Features;

    static GenerationSliceKind[] SliceKinds(IEnumerable<PlacedArtifact> artifacts) =>
        [.. artifacts.Select(_ => _.Placement.SliceKind).Distinct().Order()];

    static SliceSyntax BuildSlice(
        string name,
        GenerationSliceKind kind,
        IReadOnlyList<PlacedArtifact> artifacts,
        LoweringContext context)
    {
        var commands = LowerEach(artifacts, ArtifactKind.Command, _ => ArtifactLowering.BuildCommand(_, context), context);
        var events = LowerEach(artifacts, ArtifactKind.Event, _ => ArtifactLowering.BuildEvent(_, context), context);
        var queries = LowerEach(artifacts, ArtifactKind.Query, _ => ArtifactLowering.BuildQuery(_, context), context);
        var readModels = LowerEach(artifacts, ArtifactKind.ReadModel, _ => ArtifactLowering.BuildReadModel(_, context), context);
        var reducers = LowerEach(artifacts, ArtifactKind.Reducer, _ => ArtifactLowering.BuildReducer(_, context), context);
        var specifications = context.SpecificationsFor(artifacts[0].Placement);
        return new(
            SliceTypeFrom(kind),
            name,
            events,
            commands,
            queries,
            [],
            [],
            [],
            [],
            [],
            specifications,
            Generated,
            ReadModels: readModels,
            Reducers: reducers);
    }

    static T[] LowerEach<T>(
        IReadOnlyList<PlacedArtifact> artifacts,
        ArtifactKind kind,
        Func<ArtifactDefinition, T?> build,
        LoweringContext context)
        where T : class
    {
        var lowered = new List<T>();
        foreach (var artifact in artifacts
                     .Where(_ => _.Definition.Key.Kind == kind)
                     .OrderBy(_ => _.Definition.Name, StringComparer.Ordinal))
        {
            if (build(artifact.Definition) is not { } syntax)
            {
                continue;
            }

            lowered.Add(syntax);
            var declaration = GenerationFactSemanticKey.Artifact(artifact.Definition);
            context.Sink.Coverage.Declared(declaration, syntax);
            context.Sink.Coverage.Lowered(declaration, declaration);
            context.Sink.Coverage.Lowered(GenerationFactSemanticKey.Placement(artifact.Definition.Key, artifact.Placement), declaration);
        }

        return [.. lowered];
    }

    static SliceSyntax? BuildSliceGroup(string name, IReadOnlyList<PlacedArtifact> artifacts, LoweringContext context)
    {
        var kinds = SliceKinds(artifacts);
        if (KindProblem(name, kinds) is not { } problem)
        {
            return BuildSlice(name, kinds[0], artifacts, context);
        }

        OmitSlice(SliceDiagnostic(problem, artifacts), artifacts, context.Sink);
        return null;
    }

    static GenerationDiagnostic? KindProblem(string name, GenerationSliceKind[] kinds)
    {
        if (kinds.Where(IsUnsupportedKind).Cast<GenerationSliceKind?>().FirstOrDefault() is { } unsupportedKind)
        {
            return Warning(
                GenerationDiagnosticCodes.UnsupportedSliceKind,
                OutcomeFor(unsupportedKind, GenerationSliceKind.Unknown),
                $"Slice '{name}' uses unknown or undefined GenerationSliceKind value '{(int)unsupportedKind}' and was omitted");
        }

        return kinds.Length > 1
            ? Warning(
                GenerationDiagnosticCodes.ConflictingSliceKind,
                GenerationDiagnosticOutcome.Conflict,
                $"Slice '{name}' was assigned incompatible kinds: {string.Join(", ", kinds)}") with
            {
                Severity = GenerationDiagnosticSeverity.Error
            }
            : null;
    }

    static bool IsUnsupportedKind(GenerationSliceKind kind) => kind == GenerationSliceKind.Unknown || !Enum.IsDefined(kind);

    static void OmitSlice(GenerationDiagnostic diagnostic, IReadOnlyList<PlacedArtifact> artifacts, LoweringSink sink)
    {
        var isConflict = diagnostic.Outcome == GenerationDiagnosticOutcome.Conflict;
        sink.Diagnostics.Add(diagnostic);
        foreach (var artifact in artifacts)
        {
            var placement = GenerationFactSemanticKey.Placement(artifact.Definition.Key, artifact.Placement);
            sink.Coverage.Omitted(GenerationFactSemanticKey.Artifact(artifact.Definition), diagnostic);
            if (isConflict)
            {
                sink.Coverage.Conflicted(placement, diagnostic);
            }
            else
            {
                sink.Coverage.Omitted(placement, diagnostic);
            }
        }
    }

    static GenerationDiagnostic SliceDiagnostic(GenerationDiagnostic diagnostic, IReadOnlyList<PlacedArtifact> artifacts)
    {
        var firstArtifact = artifacts
            .OrderBy(_ => Canonical.Artifact(_.Definition), StringComparer.Ordinal)
            .First();
        return diagnostic with { Source = firstArtifact.Source, Subject = firstArtifact.Definition.Key.Subject };
    }

    static SliceType SliceTypeFrom(GenerationSliceKind kind) => kind switch
    {
        GenerationSliceKind.StateChange => SliceType.StateChange,
        GenerationSliceKind.StateView => SliceType.StateView,
        GenerationSliceKind.Automation => SliceType.Automation,
        GenerationSliceKind.Translate => SliceType.Translate,
        _ => throw new InvalidOperationException("Slice kinds must be validated before lowering")
    };

    sealed class FeatureNode(string name)
    {
        readonly Dictionary<string, List<PlacedArtifact>> _slices = [with(StringComparer.Ordinal)];

        public string Name { get; } = name;

        public SortedDictionary<string, FeatureNode> Children { get; } = [with(StringComparer.Ordinal)];

        public FeatureNode Feature(string featureName)
        {
            if (!Children.TryGetValue(featureName, out var feature))
            {
                feature = new(featureName);
                Children.Add(featureName, feature);
            }

            return feature;
        }

        public void Add(PlacedArtifact artifact)
        {
            if (!_slices.TryGetValue(artifact.Placement.Slice, out var artifacts))
            {
                artifacts = [];
                _slices.Add(artifact.Placement.Slice, artifacts);
            }

            artifacts.Add(artifact);
        }

        public FeatureSyntax Build(LoweringContext context)
        {
            var slices = _slices
                .OrderBy(_ => _.Key, StringComparer.Ordinal)
                .Select(_ => BuildSliceGroup(_.Key, _.Value, context))
                .Where(_ => _ is not null)
                .Cast<SliceSyntax>()
                .ToArray();

            return new(
                Name,
                [.. Children.Values.Select(_ => _.Build(context))],
                slices,
                Generated);
        }
    }
}
