// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using System.Text.RegularExpressions;
using Cratis.Screenplay.Diagnostics;

namespace Cratis.Screenplay.Generation.DotNet.Conformance;

readonly record struct ConformanceOmission(string Code, string Message, string Declaration);

internal static partial class ConformanceOmissions
{
    public static ImmutableArray<ConformanceOmission> Collect(IEnumerable<Diagnostic> diagnostics, string source)
    {
        var lines = source.ReplaceLineEndings("\n").Split('\n');
        return [.. diagnostics.Where(IsOmission).Select(diagnostic => new ConformanceOmission(
            diagnostic.Code, diagnostic.Message, Declaration(diagnostic, lines)))];
    }

    public static IEnumerable<string> Compare(ImmutableArray<ConformanceOmission> expected, ImmutableArray<ConformanceOmission> generated)
    {
        var counts = new Dictionary<ConformanceOmission, int>();
        foreach (var omission in expected)
        {
            counts[omission] = counts.GetValueOrDefault(omission) + 1;
        }

        foreach (var omission in generated)
        {
            counts[omission] = counts.GetValueOrDefault(omission) - 1;
        }

        foreach (var (omission, count) in counts.OrderBy(pair => pair.Key.Code, StringComparer.Ordinal)
                     .ThenBy(pair => pair.Key.Message, StringComparer.Ordinal).ThenBy(pair => pair.Key.Declaration, StringComparer.Ordinal))
        {
            var side = count > 0 ? "Expected" : "Generated";
            var declaration = omission.Declaration.Length > 0 ? $" ({omission.Declaration})" : string.Empty;
            for (var occurrence = 0; occurrence < Math.Abs(count); occurrence++)
            {
                yield return $"{side} Screenplay alone reports an omitted declaration: {omission.Code}: {omission.Message}{declaration}";
            }
        }
    }

    // The 7.31.0 binder also uses ReportOnlySemanticSyntax for prose and file metadata, which are not compared.
    static bool IsOmission(Diagnostic diagnostic) => diagnostic.Severity != DiagnosticSeverity.Error && diagnostic.Code switch
    {
        DiagnosticCodes.ReportOnlySemanticSyntax => IsReportOnlyDeclaration(diagnostic.Message),
        DiagnosticCodes.DeferredSemanticSyntax or DiagnosticCodes.RepeatedDependencyDeclaration or DiagnosticCodes.InvalidQueryCalendar or
        DiagnosticCodes.PartiallyLoweredProjectionSyntax or DiagnosticCodes.SecretScopeIgnoredForPii => true,
        DiagnosticCodes.LegacyProfileLayout => diagnostic.Message.Contains("this line is ignored", StringComparison.Ordinal),
        _ => false
    };

    static bool IsReportOnlyDeclaration(string message) =>
        !message.EndsWith("is authoring metadata.", StringComparison.Ordinal) &&
        !message.EndsWith("are authoring metadata.", StringComparison.Ordinal) &&
        !message.EndsWith("file reference is realization provenance.", StringComparison.Ordinal) &&
        !message.EndsWith("compliance reason is report-only authoring metadata.", StringComparison.Ordinal);

    static string Declaration(Diagnostic diagnostic, string[] lines)
    {
        // These messages identify at most the owner, not the omitted clause. Use its tokens, not its position.
        if (diagnostic.Code is not (DiagnosticCodes.InvalidQueryCalendar or DiagnosticCodes.SecretScopeIgnoredForPii) &&
            !NeedsDeclarationTokens(diagnostic.Message))
        {
            return string.Empty;
        }

        var index = diagnostic.Location.Line - 1;
        return index >= 0 && index < lines.Length
            ? string.Join(' ', DeclarationTokens().Matches(lines[index]).Where(match => match.Groups[1].Success).Select(match => match.Value))
            : string.Empty;
    }

    static bool NeedsDeclarationTokens(string message) =>
        message.StartsWith("A domain declaration", StringComparison.Ordinal) ||
        message.StartsWith("Authentication providers are", StringComparison.Ordinal) ||
        message.StartsWith("Onboarding is", StringComparison.Ordinal) ||
        message.StartsWith("Event seeding is", StringComparison.Ordinal) ||
        message.EndsWith("their own decision reads (decision 0006).", StringComparison.Ordinal);

    [GeneratedRegex("""//.*|#.*|("(?:[^"\\]|\\.)*"|(?:(?!//)[^\s#"])+)""", RegexOptions.CultureInvariant, 1000)]
    private static partial Regex DeclarationTokens();
}
