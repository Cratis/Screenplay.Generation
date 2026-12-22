// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Screenplay.Syntax;
using static Cratis.Screenplay.Generation.LoweringSupport;

namespace Cratis.Screenplay.Generation;

/// <summary>
/// Plans and lowers the application's composite value-type declarations.
/// </summary>
internal static class CompositeTypeLowering
{
    public static (IReadOnlyDictionary<string, string> Names, IReadOnlySet<string> Subjects) Plan(
        ResolvedApplicationGraph graph,
        IReadOnlyList<ArtifactDefinition> definitions,
        IReadOnlyDictionary<string, string> conceptNames,
        LoweringSink sink)
    {
        var subjects = SubjectsOf(graph, ArtifactKind.CompositeType);
        var candidates = new Dictionary<string, ArtifactDefinition>(StringComparer.Ordinal);
        foreach (var definition in definitions.Where(_ => _.Key.Kind == ArtifactKind.CompositeType))
        {
            if (definition.Key.Scope is not null)
            {
                sink.Omit(
                    ScreenplayLowerer.ArtifactKindProblem(definition, ScreenplayLowerer.SourceForArtifact(graph, definition.Key))!,
                    GenerationFactSemanticKey.Artifact(definition));
            }
            else
            {
                candidates.Add(definition.Key.Subject.Value, definition);
            }
        }

        OmitConflicts(candidates, SubjectsOf(graph, ArtifactKind.Concept), conceptNames, sink);
        OmitEmpty(graph, candidates, sink);
        OmitCycles(candidates, sink);
        return (candidates.ToDictionary(_ => _.Key, _ => _.Value.Name, StringComparer.Ordinal), subjects);
    }

    public static void OmitCaptures(
        IReadOnlyList<ArtifactDefinition> candidates,
        IEnumerable<ArtifactDefinition> artifactOwners,
        Dictionary<string, string> emittedNames,
        LoweringContext context)
    {
        if (candidates.Count == 0)
        {
            return;
        }

        // Check the fallback spelling once: removing a composite can expose a plain name,
        // but cannot change a name resolved to an emitted concept.
        var references = candidates.Concat(artifactOwners)
            .SelectMany(owner => owner.Properties.Select(property => (Owner: owner.Name, Property: property)))
            .ToLookup(reference => context.TypeNameWithoutComposite(reference.Property.Type), StringComparer.Ordinal);
        foreach (var candidate in candidates)
        {
            var conflicts = references[candidate.Name]
                .Where(reference => LoweringContext.CompositeSubject(reference.Property.Type) != candidate.Key.Subject)
                .Select(reference => DescribeCapture(candidate.Name, reference.Owner, reference.Property))
                .Distinct(StringComparer.Ordinal)
                .Order(StringComparer.Ordinal)
                .ToArray();
            if (conflicts.Length > 0)
            {
                ReportConflict([candidate], conflicts, context.Sink);
                emittedNames.Remove(candidate.Key.Subject.Value);
            }
        }
    }

    public static TypeSyntax[] Lower(IReadOnlyList<ArtifactDefinition> definitions, LoweringContext context) =>
    [
        .. definitions
            .OrderBy(_ => _.Name, StringComparer.Ordinal)
            .ThenBy(_ => _.Key.Subject.Value, StringComparer.Ordinal)
            .Select(definition => Lower(definition, context))
    ];

    static TypeSyntax Lower(ArtifactDefinition definition, LoweringContext context)
    {
        var type = new TypeSyntax(
            definition.Name,
            ArtifactLowering.BuildProperties(definition, context),
            Generated,
            definition.Description)
        {
            File = FileFrom(definition.File)
        };
        var declaration = GenerationFactSemanticKey.Artifact(definition);
        context.Sink.Coverage.Declared(declaration, type);
        context.Sink.Coverage.Lowered(declaration, declaration);
        return type;
    }

    static HashSet<string> SubjectsOf(ResolvedApplicationGraph graph, ArtifactKind kind) =>
        graph.Artifacts.Where(_ => _.Key.Kind == kind).Select(_ => _.Key.Subject.Value).ToHashSet(StringComparer.Ordinal);

    static void OmitEmpty(ResolvedApplicationGraph graph, Dictionary<string, ArtifactDefinition> candidates, LoweringSink sink)
    {
        // Screenplay refuses a type without properties, which would fail the whole document.
        foreach (var definition in candidates.Values.Where(_ => _.Properties.Count == 0).ToArray())
        {
            sink.Omit(
                Warning(
                    GenerationDiagnosticCodes.IncompleteArtifact,
                    GenerationDiagnosticOutcome.Unsupported,
                    $"Composite type '{definition.Name}' has no properties and was omitted") with
                {
                    Source = ScreenplayLowerer.SourceForArtifact(graph, definition.Key),
                    Subject = definition.Key.Subject
                },
                GenerationFactSemanticKey.Artifact(definition));
            candidates.Remove(definition.Key.Subject.Value);
        }
    }

    static void OmitConflicts(
        Dictionary<string, ArtifactDefinition> candidates,
        HashSet<string> conceptSubjects,
        IReadOnlyDictionary<string, string> conceptNames,
        LoweringSink sink)
    {
        var emittedConceptNames = conceptNames.Values.ToHashSet(StringComparer.Ordinal);
        foreach (var group in candidates.Values.GroupBy(_ => _.Name, StringComparer.Ordinal).ToArray())
        {
            var definitions = group.OrderBy(_ => _.Key.Subject.Value, StringComparer.Ordinal).ToArray();
            var conflicts = new List<string>();
            if (definitions.Length > 1)
            {
                conflicts.Add("another composite declaration");
            }

            if (emittedConceptNames.Contains(group.Key))
            {
                conflicts.Add($"concept '{group.Key}'");
            }

            if (ConceptSyntax.PrimitiveTypes.Contains(group.Key, StringComparer.Ordinal))
            {
                conflicts.Add($"primitive '{group.Key}'");
            }

            foreach (var definition in definitions.Where(_ => conceptSubjects.Contains(_.Key.Subject.Value)))
            {
                conflicts.Add($"concept with subject '{definition.Key.Subject.Value}'");
            }

            if (conflicts.Count == 0)
            {
                continue;
            }

            ReportConflict(definitions, conflicts, sink);
            foreach (var definition in definitions)
            {
                candidates.Remove(definition.Key.Subject.Value);
            }
        }
    }

    static string DescribeCapture(string name, string owner, PropertyDefinition property)
    {
        var target = property.Type.Subject is { } subject ? $"for subject '{subject.Value}'" : "with no subject";
        return $"type reference '{name}' {target} on '{owner}.{property.Name}'";
    }

    static void ReportConflict(ArtifactDefinition[] definitions, IReadOnlyList<string> conflicts, LoweringSink sink)
    {
        var subjects = string.Join(", ", definitions.Select(_ => $"'{_.Key.Subject.Value}'"));
        var diagnostic = new GenerationDiagnostic
        {
            Code = GenerationDiagnosticCodes.ConflictingCompositeTypeName,
            Severity = GenerationDiagnosticSeverity.Error,
            Outcome = GenerationDiagnosticOutcome.Conflict,
            Subject = definitions[0].Key.Subject,
            Message = $"Composite name '{definitions[0].Name}' for subjects {subjects} conflicts with {string.Join(", ", conflicts)}"
        };
        sink.Diagnostics.Add(diagnostic);
        foreach (var definition in definitions)
        {
            sink.Coverage.Conflicted(GenerationFactSemanticKey.Artifact(definition), diagnostic);
        }
    }

    static void OmitCycles(Dictionary<string, ArtifactDefinition> candidates, LoweringSink sink)
    {
        var edges = candidates.ToDictionary(
            _ => _.Key,
            _ => _.Value.Properties.Select(property => property.Type)
                .Where(type => type.Subject is not null && type.TargetArtifactKind is null or ArtifactKind.CompositeType &&
                    candidates.ContainsKey(type.Subject.Value))
                .Select(type => type.Subject!.Value)
                .Distinct(StringComparer.Ordinal)
                .Order(StringComparer.Ordinal)
                .ToArray(),
            StringComparer.Ordinal);
        foreach (var component in StronglyConnectedComponents(edges))
        {
            if (component.Length == 1 && !edges[component[0]].Contains(component[0], StringComparer.Ordinal))
            {
                continue;
            }

            var definitions = component.Select(subject => candidates[subject]).ToArray();
            var names = string.Join(", ", definitions.Select(_ => $"'{_.Name}'"));
            var diagnostic = Warning(
                GenerationDiagnosticCodes.CyclicCompositeType,
                GenerationDiagnosticOutcome.Unsupported,
                $"Composite type declarations {names} form a cycle and were omitted") with
            {
                Subject = definitions[0].Key.Subject
            };
            sink.Omit(diagnostic, [.. definitions.Select(GenerationFactSemanticKey.Artifact)]);
            foreach (var subject in component)
            {
                candidates.Remove(subject);
            }
        }
    }

    static List<string[]> StronglyConnectedComponents(Dictionary<string, string[]> edges)
    {
        // Tarjan's algorithm: nodes remain active until the root of their component is found.
        var indices = new Dictionary<string, int>(StringComparer.Ordinal);
        var active = new HashSet<string>(StringComparer.Ordinal);
        var stack = new Stack<string>();
        var components = new List<string[]>();
        foreach (var subject in edges.Keys.Order(StringComparer.Ordinal))
        {
            if (!indices.ContainsKey(subject))
            {
                Visit(subject);
            }
        }

        return components;

        int Visit(string subject)
        {
            var index = indices.Count;
            var low = index;
            indices.Add(subject, index);
            stack.Push(subject);
            active.Add(subject);
            foreach (var target in edges[subject])
            {
                if (!indices.TryGetValue(target, out var targetIndex))
                {
                    low = Math.Min(low, Visit(target));
                }
                else if (active.Contains(target))
                {
                    low = Math.Min(low, targetIndex);
                }
            }

            if (low == index)
            {
                var component = new List<string>();
                string member;
                do
                {
                    member = stack.Pop();
                    active.Remove(member);
                    component.Add(member);
                }
                while (member != subject);

                components.Add([.. component.Order(StringComparer.Ordinal)]);
            }

            return low;
        }
    }
}
