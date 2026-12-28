// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;

namespace Cratis.Screenplay.Generation;

/// <summary>Writes generation reports as canonical UTF-8 JSON.</summary>
public static class GenerationReportWriter
{
    /// <summary>Validates, canonicalizes and serializes a generation report using RFC 8785.</summary>
    /// <param name="report">The report to write.</param>
    /// <returns>The canonical bytes for the report.</returns>
    /// <exception cref="ArgumentException">The report is invalid. The message lists refusal codes and members.</exception>
    public static ImmutableArray<byte> Write(GenerationReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        return Write(report, GenerationReportFormat.Generated);
    }

    internal static ImmutableArray<byte> Write(GenerationReport report, GenerationReportFormat format)
    {
        var refusals = GenerationReportValidator.Validate(report, format);
        if (!refusals.IsEmpty)
        {
            throw new ArgumentException(string.Join("; ", refusals.Select(refusal => $"{refusal.Code}: {refusal.Message}")), nameof(report));
        }

        var document = GenerationReportDocumentMapping.Report(GenerationReportDocumentMapping.Canonicalize(report), format);
        return [.. GenerationReportCanonicalJson.Encode(document)];
    }
}
