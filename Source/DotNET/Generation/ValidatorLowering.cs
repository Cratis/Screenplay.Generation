// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Screenplay.Syntax;
using static Cratis.Screenplay.Generation.LoweringSupport;

namespace Cratis.Screenplay.Generation;

/// <summary>Lowers only rules that apply to the command independently of the entry point used.</summary>
static class ValidatorLowering
{
    public static ValidateSyntax[] BuildValidations(ResolvedApplicationGraph graph, ArtifactDefinition command, LoweringSink sink)
    {
        var applications = Applications(graph).Where(application => application.Definition.Target == command.Key).ToArray();
        if (applications.Length == 0)
        {
            return [];
        }

        var entryPoints = graph.ValidatorEntryPoints.Where(entry => entry.Artifact == command.Key).Select(entry => entry.Method).ToHashSet();
        var candidates = applications.SelectMany(application => Candidates(application, sink));
        var rules = new List<ValidationRuleSyntax>();
        foreach (var group in candidates.GroupBy(candidate => (candidate.Application.Definition.Validator, Rule: Structural.ValidatorRule(candidate.Rule))))
        {
            var rule = group.First().Rule;
            var reason = RuleProblem(rule, command) ?? ScopeProblem(group, entryPoints);
            if (reason is not null)
            {
                foreach (var candidate in group)
                {
                    Omit(sink, candidate.Application, rule.RuleIdentity, reason);
                }

                continue;
            }

            rules.Add(new ValidationRuleSyntax(rule.Member!, ValidationRuleKind.Rule, new PathExpressionSyntax(rule.Predicate!, Generated), rule.Message, Generated, FileFrom(rule.ImplementationFile)));
            foreach (var candidate in group)
            {
                sink.Coverage.Lowered(GenerationFactSemanticKey.ValidatorApplication(candidate.Application.Definition), GenerationFactSemanticKey.Artifact(command));
            }
        }

        return rules.Count == 0 ? [] : [new DeclarativeValidateSyntax(rules, Generated)];
    }

    public static void OmitUnavailableTargets(ResolvedApplicationGraph graph, LoweringSink sink)
    {
        foreach (var application in Applications(graph))
        {
            if (!sink.Coverage.HasOutcome(GenerationFactSemanticKey.ValidatorApplication(application.Definition)))
            {
                foreach (var identity in application.Definition.RuleIdentities)
                {
                    Omit(sink, application, identity, "does not target an emitted command");
                }
            }
        }
    }

    static IEnumerable<ResolvedValidatorApplicationVariant> Applications(ResolvedApplicationGraph graph) =>
        graph.ValidatorApplications.Where(application => !application.IsConflicted).Select(application => application.Variants.Single());

    static IEnumerable<RuleCandidate> Candidates(ResolvedValidatorApplicationVariant application, LoweringSink sink)
    {
        var rules = application.Rules.ToLookup(rule => rule.RuleIdentity, StringComparer.Ordinal);
        foreach (var identity in application.Definition.RuleIdentities)
        {
            var definitions = rules[identity].ToArray();
            if (definitions.Length == 1)
            {
                yield return new(application, definitions[0]);
            }
            else
            {
                Omit(sink, application, identity, "does not have exactly one proved rule definition");
            }
        }
    }

    static string? ScopeProblem(IEnumerable<RuleCandidate> candidates, HashSet<SubjectId> entryPoints) =>
        entryPoints.SetEquals(candidates.Select(candidate => candidate.Application.Definition.EntryPoint))
            ? null
            : "is not proved active at every entry point for the command";

    static string? RuleProblem(ValidatorRuleDefinition rule, ArtifactDefinition command)
    {
        if (rule.Kind != ValidatorRuleKind.NamedPredicate)
        {
            return "has an unsupported rule kind";
        }

        if (rule.Member is null)
        {
            return "applies to the whole target and has no command-level form";
        }

        if (!IsRuleIdentifier(rule.Member) || command.Properties.Count(property => property.Name == rule.Member) != 1)
        {
            return "does not name an exact command property";
        }

        if (rule.Predicate is not { } predicate || !IsRuleIdentifier(predicate) || !IsValidImplementationFile(rule.ImplementationFile))
        {
            return "has an invalid or missing predicate name or an invalid implementation file";
        }

        return rule.Message?.StartsWith("$strings.", StringComparison.Ordinal) == true
            ? "has a literal message that would be interpreted as a string reference"
            : null;
    }

    static bool IsRuleIdentifier(string value) => value.Length > 0 &&
        (value[0] == '_' || char.IsAsciiLetter(value[0])) && value.Skip(1).All(character => character == '_' || char.IsAsciiLetterOrDigit(character));

    static bool IsValidImplementationFile(string? file) => file is null ||
        (!string.IsNullOrWhiteSpace(file) && file == file.Trim() && !file.Any(char.IsControl) &&
         !file.StartsWith('/') && !file.StartsWith('\\') && !file.StartsWith('~') &&
         !file.Contains(':', StringComparison.Ordinal) && file.Replace('\\', '/').Split('/').All(segment => segment is not ("" or "." or "..")));

    static void Omit(LoweringSink sink, ResolvedValidatorApplicationVariant application, string identity, string reason) => sink.Omit(
        Warning(
            GenerationDiagnosticCodes.UnsupportedValidatorApplicationRule,
            GenerationDiagnosticOutcome.Unsupported,
            $"Validator '{application.Definition.Validator.Value}' rule '{identity}' {reason}; omitted") with
        {
            Facts = [.. application.SupportingFacts.Where(id => id.Value.StartsWith(ValidatorApplicationDerivation.FactIdPrefix, StringComparison.Ordinal))],
            Source = FirstSource(application.Evidence),
            Subject = application.Definition.Target.Subject
        },
        GenerationFactSemanticKey.ValidatorApplication(application.Definition));

    sealed record RuleCandidate(ResolvedValidatorApplicationVariant Application, ValidatorRuleDefinition Rule);
}
