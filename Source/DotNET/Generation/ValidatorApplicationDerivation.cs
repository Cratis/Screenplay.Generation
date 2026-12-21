// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using System.Text;

namespace Cratis.Screenplay.Generation;

/// <summary>Joins independent validator observations, without inferring activation from applicability.</summary>
static class ValidatorApplicationDerivation
{
    public const string FactIdPrefix = "generation:derive:validator-applications:1:application:";

    public static GenerationDerivationRuleIdentity Rule { get; } = new() { Id = "cratis.screenplay.validator-applications", Version = "1.0.0" };

    public static ValidatorApplicationDerivationResult Derive(GenerationFact[] facts, ValidatorApplicationFact[] refused)
    {
        var authored = facts.Where(fact => fact is ValidatorDeclarationFact or ValidatorApplicabilityFact or ValidationActivationFact).ToArray();
        if (authored.Length == 0 && refused.Length == 0)
        {
            return new([], [], []);
        }

        var diagnostics = refused.Select(fact => Diagnostic(
            GenerationDiagnosticCodes.AdapterEmittedValidatorApplication,
            GenerationDiagnosticOutcome.Unsupported,
            "An adapter emitted a centrally derived validator application; it was omitted",
            fact.Subject,
            [fact])).ToList();
        var joins = Join(authored, facts.OfType<EntryPointFact>()).ToArray();
        var applications = joins.GroupBy(join => join.Applicability.Definition.Validator)
            .SelectMany(group => Applications(group, diagnostics)).ToImmutableArray();
        return new(Ids(authored.Concat(refused).Concat(joins.Select(join => join.EntryPoint))), applications, [.. diagnostics]);
    }

    public static GenerationDiagnostic Unsupported(GenerationFact fact, string reason) => Diagnostic(
        GenerationDiagnosticCodes.UnsupportedValidatorApplicationRule,
        GenerationDiagnosticOutcome.Unsupported,
        $"{GenerationFactDescription.Family(fact)} '{fact.Id.Value}' {reason}; omitted",
        fact.Subject,
        [fact]);

    static IEnumerable<JoinProof> Join(GenerationFact[] authored, IEnumerable<EntryPointFact> entries)
    {
        var entryPoints = entries.Where(entry => entry.Definition.Method == entry.Subject && entry.Definition.Artifact?.Subject is not null).ToArray();
        var exactEntries = entryPoints.GroupBy(entry => entry.Subject)
            .Where(group => group.Select(entry => entry.Definition.Artifact).Distinct().Count() == 1)
            .SelectMany(group => group).ToLookup(entry => entry.Definition.Artifact);
        var activation = authored.OfType<ValidationActivationFact>().ToLookup(fact => (fact.Definition.EntryPoint, fact.Definition.Library));
        var declarations = authored.OfType<ValidatorDeclarationFact>().ToLookup(fact => fact.Definition.Validator);

        return from applicable in authored.OfType<ValidatorApplicabilityFact>()
               from entry in exactEntries[applicable.Definition.Target]
               from declaration in declarations[applicable.Definition.Validator]
               from active in activation[(entry.Definition.Method, declaration.Definition.Library)]
               where active.Definition.Visibilities.Contains(declaration.Definition.Visibility, StringComparer.Ordinal)
               select new JoinProof(applicable, entry, declaration, active);
    }

    static IEnumerable<GenerationFactRecord> Applications(IGrouping<SubjectId, JoinProof> validator, List<GenerationDiagnostic> diagnostics)
    {
        var declarations = validator.Select(join => join.Declaration).Distinct().ToArray();
        if (ReportConflicts(validator.Key, declarations, diagnostics))
        {
            return [];
        }

        return validator.GroupBy(join => (join.Applicability.Definition.Target, join.EntryPoint.Definition.Method))
            .Select(group => BuildApplication(validator.Key, group.Key, group));
    }

    static bool ReportConflicts(SubjectId validator, ValidatorDeclarationFact[] declarations, List<GenerationDiagnostic> diagnostics)
    {
        var obligations = declarations.SelectMany(fact => fact.Definition.Rules.Select(rule => (Fact: fact, Rule: rule)));
        var conflict = false;
        foreach (var rule in obligations.GroupBy(pair => pair.Rule.RuleIdentity, StringComparer.Ordinal))
        {
            if (rule.Select(pair => Structural.ValidatorRule(pair.Rule)).Distinct(StringComparer.Ordinal).Count() > 1)
            {
                conflict = true;
                diagnostics.Add(Diagnostic(
                    GenerationDiagnosticCodes.ConflictingValidatorRule,
                    GenerationDiagnosticOutcome.Conflict,
                    $"Validator '{validator.Value}' has incompatible definitions for rule '{rule.Key}'; omitted",
                    validator,
                    [.. rule.Select(pair => pair.Fact)]));
            }
        }

        return conflict;
    }

    static GenerationFactRecord BuildApplication(SubjectId validator, (ArtifactKey Target, SubjectId Method) target, IEnumerable<JoinProof> proofs)
    {
        var joins = proofs.ToArray();
        var definition = new ValidatorApplicationDefinition
        {
            Validator = validator,
            Target = target.Target,
            EntryPoint = target.Method,
            RuleIdentities = [.. joins.SelectMany(join => join.Declaration.Definition.Rules).Select(rule => rule.RuleIdentity).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)]
        };
        var inputs = joins.SelectMany(join => join.Inputs).ToArray();
        return new()
        {
            Fact = new ValidatorApplicationFact
            {
                Id = new() { Value = FactIdPrefix + Convert.ToHexString(Encoding.UTF8.GetBytes(Structural.ValidatorApplicationKey(definition))) },
                Subject = target.Method,
                Evidence = OrderedEvidence(joins.Select(join => join.Applicability.Evidence))[0],
                Definition = definition
            },
            Lineage = new() { Producer = Rule, Inputs = Ids(inputs), Evidence = OrderedEvidence(inputs.Select(fact => fact.Evidence)) }
        };
    }

    static GenerationDiagnostic Diagnostic(string code, GenerationDiagnosticOutcome outcome, string message, SubjectId subject, GenerationFact[] facts) => new()
    {
        Code = code,
        Severity = code == GenerationDiagnosticCodes.UnsupportedValidatorApplicationRule ? GenerationDiagnosticSeverity.Warning : GenerationDiagnosticSeverity.Error,
        Outcome = outcome,
        Message = message,
        Subject = subject,
        Facts = Ids(facts),
        Source = LoweringSupport.FirstSource(facts.Select(fact => fact.Evidence))
    };

    static ImmutableArray<FactId> Ids(IEnumerable<GenerationFact> facts) => [.. facts.Select(fact => fact.Id).Distinct().OrderBy(id => id.Value, StringComparer.Ordinal)];

    static ImmutableArray<Evidence> OrderedEvidence(IEnumerable<Evidence> evidence) =>
        [.. evidence.DistinctBy(Canonical.Evidence, StringComparer.Ordinal).OrderBy(Canonical.Evidence, StringComparer.Ordinal)];

    sealed record JoinProof(ValidatorApplicabilityFact Applicability, EntryPointFact EntryPoint, ValidatorDeclarationFact Declaration, ValidationActivationFact Activation)
    {
        public GenerationFact[] Inputs => [Applicability, EntryPoint, Declaration, Activation];
    }
}

sealed record ValidatorApplicationDerivationResult(ImmutableArray<FactId> Inputs, ImmutableArray<GenerationFactRecord> Facts, ImmutableArray<GenerationDiagnostic> Diagnostics);
