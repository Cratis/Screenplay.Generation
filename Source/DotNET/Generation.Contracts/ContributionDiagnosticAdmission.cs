// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation;

/// <summary>
/// Admits the diagnostics an adapter contribution carries.
/// </summary>
static class ContributionDiagnosticAdmission
{
    public static void Validate(
        (string AdapterId, HashSet<string> FactIds, ISourceAuthorityValidator? Authority) owner,
        GenerationDiagnostic diagnostic,
        int index,
        AdapterContributionAdmissionContext context)
    {
        var path = $"Contribution.Diagnostics[{index}]";
        if (diagnostic.Lineage is not null)
        {
            context.Add(AdapterContributionAdmissionDiagnosticCode.InvalidContributionDiagnostic, $"{path}.Lineage", "Diagnostic lineage is engine-owned");
        }
        if (!AdapterContributionText.IsRequired(diagnostic.Code))
        {
            context.Add(
                AdapterContributionAdmissionDiagnosticCode.InvalidContributionDiagnostic,
                $"{path}.Code",
                "Contribution diagnostic code is required");
        }

        if (!AdapterContributionText.IsRequired(diagnostic.Message))
        {
            context.Add(
                AdapterContributionAdmissionDiagnosticCode.InvalidContributionDiagnostic,
                $"{path}.Message",
                "Contribution diagnostic message is required");
        }

        context.Enum(diagnostic.Severity, GenerationDiagnosticSeverity.Unknown, $"{path}.Severity");
        if (diagnostic.Outcome is { } outcome && !Enum.IsDefined(outcome))
        {
            context.Add(
                AdapterContributionAdmissionDiagnosticCode.UndefinedEnumValue,
                $"{path}.Outcome",
                $"{path}.Outcome contains undefined {nameof(GenerationDiagnosticOutcome)} value '{(int)outcome}'");
        }

        ValidateLinkedFacts((owner.AdapterId, owner.FactIds), diagnostic, path, context);

        if (diagnostic.Subject is not null)
        {
            AdapterContributionAdmissionValidator.ValidateSubject(diagnostic.Subject, $"{path}.Subject", null, context);
        }

        if (diagnostic.Source is not null)
        {
            AdapterContributionAdmissionValidator.ValidateSource(new SourceReference(diagnostic.Source, $"{path}.Source", null, diagnostic.Subject), owner.Authority, context);
        }
    }

    static void ValidateLinkedFacts(
        (string AdapterId, HashSet<string> FactIds) producer,
        GenerationDiagnostic diagnostic,
        string path,
        AdapterContributionAdmissionContext context)
    {
        HashSet<string> linkedFactIds = [with(StringComparer.Ordinal)];
        var factPrefix = $"{producer.AdapterId}:";
        for (var factIndex = 0; factIndex < diagnostic.Facts.Length; factIndex++)
        {
            var linkedFact = diagnostic.Facts[factIndex];
            var factPath = $"{path}.Facts[{factIndex}]";
            if (!IsScopedFactIdentity(linkedFact.Value, factPrefix))
            {
                context.Add(
                    AdapterContributionAdmissionDiagnosticCode.InvalidContributionDiagnostic,
                    factPath,
                    $"Contribution diagnostic fact identity '{linkedFact.Value}' must be normalized and scoped beneath producer '{producer.AdapterId}:'");
            }
            else if (!producer.FactIds.Contains(linkedFact.Value))
            {
                context.Add(
                    AdapterContributionAdmissionDiagnosticCode.InvalidContributionDiagnostic,
                    factPath,
                    $"Contribution diagnostic references fact '{linkedFact.Value}' that is not part of the contribution");
            }

            if (!linkedFactIds.Add(linkedFact.Value))
            {
                context.Add(
                    AdapterContributionAdmissionDiagnosticCode.InvalidContributionDiagnostic,
                    factPath,
                    $"Contribution diagnostic references fact '{linkedFact.Value}' more than once");
            }
        }
    }

    static bool IsScopedFactIdentity(string value, string factPrefix) =>
        AdapterContributionText.IsNormalized(value, false) &&
        value.Length != factPrefix.Length &&
        value.StartsWith(factPrefix, StringComparison.Ordinal);
}
