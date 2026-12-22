// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet;

static class DotNetEnumNameConflicts
{
    static readonly HashSet<string> _primitiveNames = new(["Bool", "Date", "DateTime", "Decimal", "Int", "String", "Uuid"], StringComparer.Ordinal);

    public static IReadOnlyList<AdapterContribution> WithoutConflictingNames(IReadOnlyList<AdapterContribution> contributions)
    {
        var concepts = contributions.SelectMany(contribution => ConceptsIn(contribution.Facts)).ToArray();
        var enums = EnumSubjectsIn(contributions, concepts);
        var conflicts = concepts
            .GroupBy(fact => fact.Definition.Name, StringComparer.Ordinal)
            .Select(group => new { Name = group.Key, Subjects = group.Select(fact => fact.Subject).Distinct().ToArray() })
            .Where(group => group.Subjects.Length > 1)
            .SelectMany(group => group.Subjects.Where(enums.Contains).Select(subject => new { Subject = subject, group.Name, Others = group.Subjects.Length - 1 }))
            .OrderBy(conflict => conflict.Name, StringComparer.Ordinal)
            .DistinctBy(conflict => conflict.Subject)
            .ToDictionary(conflict => conflict.Subject, conflict => ConflictingName(conflict.Name, conflict.Others));

        return Drop(contributions, conflicts);
    }

    public static IReadOnlyList<AdapterContribution> WithoutCapturedNames(IReadOnlyList<AdapterContribution> contributions)
    {
        var concepts = contributions.SelectMany(contribution => ConceptsIn(contribution.Facts)).ToArray();
        var enums = EnumSubjectsIn(contributions, concepts);
        var subjects = concepts.Select(concept => concept.Subject).ToHashSet();
        var plainNames = contributions.SelectMany(contribution => PlainTypeNames(contribution.Facts, subjects)).ToHashSet(StringComparer.Ordinal);
        var captured = concepts
            .Where(concept => enums.Contains(concept.Subject) && plainNames.Contains(concept.Definition.Name))
            .OrderBy(concept => concept.Definition.Name, StringComparer.Ordinal)
            .DistinctBy(concept => concept.Subject)
            .ToDictionary(concept => concept.Subject, concept => CapturedName(concept.Definition.Name));

        return Drop(contributions, captured);
    }

    public static IEnumerable<ArtifactFact> ConceptsIn(IReadOnlyList<GenerationFact> facts) => facts
        .OfType<ArtifactFact>()
        .Where(fact => fact.Definition.Key.Kind == ArtifactKind.Concept);

    public static IReadOnlyList<GenerationFact> WithoutDroppedEnums(IReadOnlyList<GenerationFact> facts, IReadOnlySet<SubjectId> dropped) =>
    [
        .. facts.Where(fact => KeepFact(fact, dropped)).Select(fact => WithoutDroppedReferences(fact, dropped))
    ];

    static IEnumerable<string> PlainTypeNames(IReadOnlyList<GenerationFact> facts, HashSet<SubjectId> concepts) => facts
        .OfType<ArtifactFact>()
        .SelectMany(artifact => artifact.Definition.Properties)
        .Select(property => property.Type)
        .Where(type => type.TargetArtifactKind is not (null or ArtifactKind.Concept) || type.Subject is null || !concepts.Contains(type.Subject))
        .Select(type => type.Name)
        .Concat(facts.OfType<ArtifactMemberTypeUseFact>().Where(DotNetMemberTypeUses.NamesElementType).Select(fact => fact.Definition.Type)
            .Where(type => type.ObservedTypeSubject is null || !concepts.Contains(type.ObservedTypeSubject))
            .Select(type => type.Name))
        .Where(name => !_primitiveNames.Contains(name));

    static HashSet<SubjectId> EnumSubjectsIn(IReadOnlyList<AdapterContribution> contributions, IReadOnlyList<ArtifactFact> concepts)
    {
        var representations = contributions.SelectMany(contribution => contribution.Facts)
            .OfType<ConceptRepresentationFact>()
            .Where(IsEnumRepresentation)
            .Select(fact => fact.Definition.Concept)
            .ToHashSet();

        return
        [
            .. concepts.GroupBy(concept => concept.Subject)
                .Where(group => representations.Contains(group.Key) && group.All(IsEnumConcept))
                .Select(group => group.Key)
        ];
    }

    static IReadOnlyList<AdapterContribution> Drop(IReadOnlyList<AdapterContribution> contributions, Dictionary<SubjectId, string> dropped)
    {
        if (dropped.Count == 0)
        {
            return contributions;
        }

        var reporters = contributions
            .SelectMany((contribution, index) => ConceptsIn(contribution.Facts).Select(fact => new { Index = index, Fact = fact }))
            .Where(reporter => dropped.ContainsKey(reporter.Fact.Subject))
            .DistinctBy(reporter => reporter.Fact.Subject)
            .OrderBy(reporter => reporter.Fact.Subject.Value, StringComparer.Ordinal)
            .ToLookup(reporter => reporter.Index);
        var subjects = dropped.Keys.ToHashSet();
        return
        [
            .. contributions.Select((contribution, index) => contribution with
            {
                Facts = WithoutDroppedEnums(contribution.Facts, subjects),
                Diagnostics = [.. contribution.Diagnostics, .. reporters[index].Select(reporter => Conflict(reporter.Fact, dropped[reporter.Fact.Subject]))]
            })
        ];
    }

    static bool KeepFact(GenerationFact fact, IReadOnlySet<SubjectId> dropped) => fact switch
    {
        ArtifactFact artifact => artifact.Definition.Key.Kind != ArtifactKind.Concept || !dropped.Contains(artifact.Subject),
        ConceptRepresentationFact representation => !dropped.Contains(representation.Definition.Concept) || !IsEnumRepresentation(representation),
        _ => true
    };

    static GenerationFact WithoutDroppedReferences(GenerationFact fact, IReadOnlySet<SubjectId> dropped)
    {
        bool IsDropped(PropertyDefinition property) => property.Type.Subject is { } subject && dropped.Contains(subject);

        return fact is ArtifactFact artifact && artifact.Definition.Properties.Any(IsDropped)
            ? artifact with
            {
                Definition = artifact.Definition with
                {
                    Properties = [.. artifact.Definition.Properties.Select(property => IsDropped(property)
                        ? property with { Type = property.Type with { Subject = null } }
                        : property)]
                }
            }
            : fact;
    }

    static bool IsEnumConcept(ArtifactFact fact) =>
        string.Equals(fact.Id.Value, DotNetEnumConceptFacts.ConceptId(fact.Evidence.Adapter, fact.Subject), StringComparison.Ordinal);

    static bool IsEnumRepresentation(ConceptRepresentationFact fact) =>
        fact.Definition.Kind == ConceptRepresentationKind.Enumeration &&
        string.Equals(fact.Id.Value, DotNetEnumConceptFacts.RepresentationId(fact.Evidence.Adapter, fact.Subject), StringComparison.Ordinal);

    static string ConflictingName(string name, int others) =>
        $"Enum '{name}' shares its Screenplay concept name with {others} other source subject{(others == 1 ? string.Empty : "s")}; it is not declared as a concept and its uses keep the plain type name without a concept reference";

    static string CapturedName(string name) =>
        $"Enum '{name}' shares its Screenplay type name with a different type used without a concept reference, which would resolve to this enumeration; it is not declared as a concept and its uses keep the plain type name without a concept reference";

    static GenerationDiagnostic Conflict(ArtifactFact concept, string message) => new()
    {
        Code = DotNetEnumDiagnosticCodes.EnumConceptNameConflict,
        Severity = GenerationDiagnosticSeverity.Warning,
        Outcome = GenerationDiagnosticOutcome.Conflict,
        Subject = concept.Subject,
        Source = concept.Evidence.Source,
        Message = message
    };
}
