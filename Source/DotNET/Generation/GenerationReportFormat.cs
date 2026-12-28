// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation;

/// <summary>
/// Represents what differs between the report schemas that this package writes.
/// </summary>
/// <param name="SchemaVersion">The schema version written in the report.</param>
/// <param name="HasGeneratedSource">Whether the report has a fingerprint of the generated source.</param>
/// <param name="LinkBasis">Who vouches for the links from facts to declarations, or null when generation made them.</param>
internal sealed record GenerationReportFormat(string SchemaVersion, bool HasGeneratedSource, string? LinkBasis)
{
    /// <summary>
    /// Gets the format of a report for a document this pipeline generated.
    /// </summary>
    public static GenerationReportFormat Generated { get; } = new(GenerationReport.CurrentSchemaVersion, true, null);

    /// <summary>
    /// Gets the format of a report for a document another generator printed.
    /// </summary>
    /// <param name="hasGeneratedSource">Whether a document was printed.</param>
    /// <returns>The format.</returns>
    public static GenerationReportFormat Printed(bool hasGeneratedSource) =>
        new(PrintedDocumentReport.CurrentSchemaVersion, hasGeneratedSource, PrintedDocumentReport.CallerStatedLinkBasis);
}
