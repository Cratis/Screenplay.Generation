// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation;

internal sealed record ResolvedSpecificationFacts(
    ResolvedSpecificationScenario[] Scenarios,
    ResolvedSpecificationStep[] Steps,
    ResolvedSpecificationValue[] Values);

internal static class SpecificationFactResolver
{
    static readonly FactResolution<SpecificationScenarioFact, SpecificationScenarioDefinition, ResolvedSpecificationScenarioVariant, ResolvedSpecificationScenario> _scenarioResolution = new(
        fact => fact.Definition,
        fact => fact.Evidence,
        definition => Structural.SpecificationScenarioKey(definition.Key),
        definition => Canonical.SpecificationScenarioKey(definition.Key),
        Structural.SpecificationScenario,
        Canonical.SpecificationScenario,
        (definition, evidence) => new() { Definition = definition, Evidence = evidence },
        variants => new() { Key = variants[0].Definition.Key, Variants = variants },
        scenario => scenario.IsConflicted ? ConflictFor(scenario) : null);

    static readonly FactResolution<SpecificationStepFact, SpecificationStepDefinition, ResolvedSpecificationStepVariant, ResolvedSpecificationStep> _stepResolution = new(
        fact => fact.Definition,
        fact => fact.Evidence,
        definition => Structural.SpecificationStepKey(definition.Key),
        definition => Canonical.SpecificationStepKey(definition.Key),
        Structural.SpecificationStep,
        Canonical.SpecificationStep,
        (definition, evidence) => new() { Definition = definition, Evidence = evidence },
        variants => new() { Key = variants[0].Definition.Key, Variants = variants },
        step => step.IsConflicted ? ConflictFor(step) : null);

    static readonly FactResolution<SpecificationValueFact, SpecificationValueDefinition, ResolvedSpecificationValueVariant, ResolvedSpecificationValue> _valueResolution = new(
        fact => fact.Definition,
        fact => fact.Evidence,
        definition => Structural.SpecificationValueKey(definition.Key),
        definition => Canonical.SpecificationValueKey(definition.Key),
        Structural.SpecificationValue,
        Canonical.SpecificationValue,
        (definition, evidence) => new() { Definition = definition, Evidence = evidence },
        variants => new() { Key = variants[0].Definition.Key, Variants = variants },
        value => value.IsConflicted ? ConflictFor(value) : null);

    public static ResolvedSpecificationFacts Resolve(
        IEnumerable<SpecificationScenarioFact> scenarioFacts,
        IEnumerable<SpecificationStepFact> stepFacts,
        IEnumerable<SpecificationValueFact> valueFacts,
        List<GenerationDiagnostic> diagnostics)
    {
        var scenarios = ResolveFacts(
            scenarioFacts.Where(fact => ValidateScenarioFact(fact, diagnostics)),
            _scenarioResolution,
            diagnostics);
        var steps = ResolveFacts(stepFacts, _stepResolution, diagnostics);
        var values = ResolveFacts(valueFacts, _valueResolution, diagnostics);
        return new(scenarios, steps, values);
    }

    static TResolved[] ResolveFacts<TFact, TDefinition, TVariant, TResolved>(
        IEnumerable<TFact> facts,
        FactResolution<TFact, TDefinition, TVariant, TResolved> resolution,
        List<GenerationDiagnostic> diagnostics) =>
        [
            .. facts
                .GroupBy(fact => resolution.StructuralKey(resolution.DefinitionOf(fact)), StringComparer.Ordinal)
                .OrderBy(group => resolution.CanonicalKey(resolution.DefinitionOf(group.First())), StringComparer.Ordinal)
                .ThenBy(group => group.Key, StringComparer.Ordinal)
                .Select(group =>
                {
                    var resolved = resolution.CreateResolved(ResolveVariants(group, resolution));
                    if (resolution.ConflictOf(resolved) is { } conflict)
                    {
                        diagnostics.Add(conflict);
                    }

                    return resolved;
                })
        ];

    static TVariant[] ResolveVariants<TFact, TDefinition, TVariant, TResolved>(
        IEnumerable<TFact> group,
        FactResolution<TFact, TDefinition, TVariant, TResolved> resolution) =>
        [
            .. group
                .GroupBy(fact => resolution.StructuralDefinition(resolution.DefinitionOf(fact)), StringComparer.Ordinal)
                .OrderBy(variant => resolution.CanonicalDefinition(resolution.DefinitionOf(variant.First())), StringComparer.Ordinal)
                .ThenBy(variant => variant.Key, StringComparer.Ordinal)
                .Select(variant => resolution.CreateVariant(
                    resolution.DefinitionOf(variant.First()),
                    OrderedEvidence(variant.Select(resolution.EvidenceOf))))
        ];

    static bool ValidateScenarioFact(
        SpecificationScenarioFact fact,
        List<GenerationDiagnostic> diagnostics)
    {
        if (fact.Subject == fact.Definition.Key.Scenario)
        {
            return true;
        }

        diagnostics.Add(new GenerationDiagnostic
        {
            Code = GenerationDiagnosticCodes.InvalidSpecificationFact,
            Severity = GenerationDiagnosticSeverity.Error,
            Outcome = GenerationDiagnosticOutcome.Unsupported,
            Message = $"Specification scenario fact '{fact.Id.Value}' targets '{fact.Definition.Key.Scenario.Value}' but asserts subject '{fact.Subject.Value}'",
            Source = fact.Evidence.Source,
            Subject = fact.Subject
        });
        return false;
    }

    static Evidence[] OrderedEvidence(IEnumerable<Evidence> evidence) =>
        [.. evidence
            .GroupBy(Canonical.Evidence, StringComparer.Ordinal)
            .OrderBy(group => group.Key, StringComparer.Ordinal)
            .Select(group => group.First())];

    static SourceRange? FirstSource(IEnumerable<Evidence> evidence) =>
        evidence
            .Where(item => item.Source is not null)
            .OrderBy(Canonical.Evidence, StringComparer.Ordinal)
            .Select(item => item.Source)
            .FirstOrDefault();

    static GenerationDiagnostic ConflictFor(ResolvedSpecificationScenario scenario) => new()
    {
        Code = GenerationDiagnosticCodes.ConflictingSpecificationScenario,
        Severity = GenerationDiagnosticSeverity.Error,
        Outcome = GenerationDiagnosticOutcome.Conflict,
        Message = $"Specification scenario '{scenario.Key.Scenario.Value}' has {scenario.Variants.Count} incompatible definitions",
        Source = FirstSource(scenario.Variants.SelectMany(variant => variant.Evidence)),
        Subject = scenario.Key.Scenario
    };

    static GenerationDiagnostic ConflictFor(ResolvedSpecificationStep step) => new()
    {
        Code = GenerationDiagnosticCodes.ConflictingSpecificationStep,
        Severity = GenerationDiagnosticSeverity.Error,
        Outcome = GenerationDiagnosticOutcome.Conflict,
        Message = $"Specification step '{step.Key.Index}' in '{step.Key.Scenario.Scenario.Value}' has {step.Variants.Count} incompatible definitions",
        Source = FirstSource(step.Variants.SelectMany(variant => variant.Evidence)),
        Subject = step.Key.Scenario.Scenario
    };

    static GenerationDiagnostic ConflictFor(ResolvedSpecificationValue value) => new()
    {
        Code = GenerationDiagnosticCodes.ConflictingSpecificationValue,
        Severity = GenerationDiagnosticSeverity.Error,
        Outcome = GenerationDiagnosticOutcome.Conflict,
        Message = $"Specification value '{string.Join('.', value.Key.Path)}' in step '{value.Key.Step.Index}' has {value.Variants.Count} incompatible definitions",
        Source = FirstSource(value.Variants.SelectMany(variant => variant.Evidence)),
        Subject = value.Key.Step.Scenario.Scenario
    };

    sealed record FactResolution<TFact, TDefinition, TVariant, TResolved>(
        Func<TFact, TDefinition> DefinitionOf,
        Func<TFact, Evidence> EvidenceOf,
        Func<TDefinition, string> StructuralKey,
        Func<TDefinition, string> CanonicalKey,
        Func<TDefinition, string> StructuralDefinition,
        Func<TDefinition, string> CanonicalDefinition,
        Func<TDefinition, IReadOnlyList<Evidence>, TVariant> CreateVariant,
        Func<TVariant[], TResolved> CreateResolved,
        Func<TResolved, GenerationDiagnostic?> ConflictOf);
}
