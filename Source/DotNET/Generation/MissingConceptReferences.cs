// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation;

internal static class MissingConceptReferences
{
    internal static bool IsMissing(PropertyDefinition property, IReadOnlySet<string> knownTypeSubjects) =>
        property.Type.Subject is { } subject && !knownTypeSubjects.Contains(subject.Value);

    internal static bool Omits(
        ArtifactDefinition owner,
        PropertyDefinition property,
        IReadOnlySet<string> knownTypeSubjects,
        IReadOnlySet<ArtifactMemberKey> conceptOnlyMembers) =>
        IsMissing(property, knownTypeSubjects) && !conceptOnlyMembers.Contains(new() { Artifact = owner.Key, Name = property.Name });

    internal static HashSet<ArtifactKey> OmittedBeforeSplitting(
        ResolvedArtifact[] artifacts,
        IReadOnlyList<ResolvedConceptRepresentation> representations,
        IReadOnlySet<ArtifactMemberKey> conceptOnlyMembers)
    {
        var definitions = artifacts.Where(artifact => !artifact.IsConflicted).Select(artifact => artifact.Variants.Single().Definition).ToArray();
        var unscopedConcepts = definitions.Where(definition => definition.Key is { Kind: ArtifactKind.Concept, Scope: null }).ToArray();
        var compositeSubjects = artifacts.Where(artifact => artifact.Key.Kind == ArtifactKind.CompositeType).Select(artifact => artifact.Key.Subject.Value);
        var knownTypeSubjects = ConceptLowering.Emitted(unscopedConcepts, representations).Keys.Concat(compositeSubjects).ToHashSet(StringComparer.Ordinal);

        // Unsupported kinds cannot be emitted regardless of their concept references and keep their own-scope splitting rule.
        return
        [
            .. definitions.Where(definition => LoweringSupport.CanLower(definition.Key.Kind) &&
                    definition.Properties.Any(property => Omits(definition, property, knownTypeSubjects, conceptOnlyMembers)))
                .Select(definition => definition.Key)
        ];
    }
}
