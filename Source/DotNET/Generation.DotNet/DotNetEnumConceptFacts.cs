// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet;

/// <summary>
/// Nominates enum concepts from the exact authored .NET declarations of field types used by admitted artifacts.
/// </summary>
public static class DotNetEnumConceptFacts
{
    /// <summary>
    /// Appends enum concepts and representations in subject order and binds legacy properties to exact concept subjects.
    /// </summary>
    /// <param name="context">The analyzed projects establishing source authority and exact type subjects.</param>
    /// <param name="contribution">The adapter's contribution containing its admitted artifact fields.</param>
    /// <returns>The contribution with the surviving nominations and any enum diagnostics.</returns>
    public static AdapterContribution AddTo(DotNetAnalysisContext context, AdapterContribution contribution)
    {
        var fields = new DotNetEnumFieldReferences(context);
        var referenced = fields.ReferencedSubjects(contribution.Facts);
        var nominations = fields.NominationsFor(referenced, contribution.Adapter);
        var unique = WithoutConflictingNames([WithLegacyNominations(contribution, nominations)])[0];
        return WithoutCapturedNames([fields.Bind(unique)])[0];
    }

    /// <summary>
    /// Nominates authored enum concepts and representations for exact, unscoped enum targets observed by member type uses.
    /// </summary>
    /// <remarks>
    /// New declarations yield to name conflicts during generation. Optional collections can nominate enum concepts,
    /// but collections with optional or nested collection elements cannot. If a nominated enum cannot be represented and no declaration is retained,
    /// or an existing declaration is removed because its numbers cannot be preserved, its unscoped member type uses
    /// from this adapter receive target omissions without changing the type uses. A legacy jagged-array view neither
    /// nominates nor omits its element type, because the view has no element target.
    /// </remarks>
    /// <param name="context">The analyzed projects establishing source authority and exact type subjects.</param>
    /// <param name="contribution">The adapter's contribution containing its member type uses and declarations.</param>
    /// <returns>The contribution with atomic enum declarations, representations, and intentional target omissions.</returns>
    public static AdapterContribution AddToAtomic(DotNetAnalysisContext context, AdapterContribution contribution) =>
        DotNetAtomicEnumNominations.AddTo(context, contribution);

    /// <summary>
    /// Removes nominated enums that share a concept name with a different subject, preserving independently declared concepts.
    /// </summary>
    /// <param name="contributions">The contributions to normalize together.</param>
    /// <returns>The contributions without conflicting enum declarations and with located conflict diagnostics.</returns>
    public static IReadOnlyList<AdapterContribution> WithoutConflictingNames(IReadOnlyList<AdapterContribution> contributions) =>
        DotNetEnumNameConflicts.WithoutConflictingNames(contributions);

    /// <summary>
    /// Removes nominated enums that would capture the plain type name of a different field type.
    /// </summary>
    /// <param name="contributions">The contributions to normalize together, with legacy property references already bound.</param>
    /// <returns>The contributions without capturing enum declarations and with located conflict diagnostics.</returns>
    public static IReadOnlyList<AdapterContribution> WithoutCapturedNames(IReadOnlyList<AdapterContribution> contributions) =>
        DotNetEnumNameConflicts.WithoutCapturedNames(contributions);

    internal static string ConceptId(AdapterIdentity adapter, SubjectId subject) => $"{adapter.Id}:concept:{subject.Value}";

    internal static string RepresentationId(AdapterIdentity adapter, SubjectId subject) => $"{adapter.Id}:concept-representation:{subject.Value}";

    static ArtifactFact ConceptFact(SubjectId subject, string name, Evidence evidence) => new()
    {
        Id = new FactId { Value = ConceptId(evidence.Adapter, subject) },
        Subject = subject,
        Evidence = evidence,
        Definition = new ArtifactDefinition
        {
            Key = new ArtifactKey { Subject = subject, Kind = ArtifactKind.Concept },
            Name = name,
            File = evidence.Source?.Path
        }
    };

    static AdapterContribution WithLegacyNominations(AdapterContribution contribution, IEnumerable<DotNetEnumNomination> nominations)
    {
        var concepts = DotNetEnumNameConflicts.ConceptsIn(contribution.Facts).Select(concept => concept.Subject).ToHashSet();
        List<GenerationFact> facts = [.. contribution.Facts];
        List<GenerationDiagnostic> diagnostics = [.. contribution.Diagnostics];
        HashSet<SubjectId> unnumberable = [];
        foreach (var nomination in nominations)
        {
            if (nomination.Omission is { } omission)
            {
                diagnostics.Add(omission);
            }

            if (nomination.HasUnpreservableNumbers)
            {
                unnumberable.Add(nomination.Subject);
            }

            if (nomination.Representation is not { } representation)
            {
                continue;
            }

            if (concepts.Add(nomination.Subject))
            {
                facts.Add(ConceptFact(nomination.Subject, nomination.Name, nomination.Evidence));
            }

            facts.Add(representation);
        }

        // Numbering must survive exactly even when another convention has already declared the enum as a concept.
        return contribution with
        {
            Facts = DotNetEnumNameConflicts.WithoutDroppedEnums(facts, unnumberable),
            Diagnostics = diagnostics
        };
    }
}
