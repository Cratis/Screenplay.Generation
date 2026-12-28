// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;

namespace Cratis.Screenplay.Generation;

/// <summary>Contains the fingerprints embedded in the report for a printed document.</summary>
public sealed record PrintedDocumentReportFingerprints
{
    /// <summary>Gets the fingerprint of the exact document text, or null when no document was printed.</summary>
    public GenerationReportFingerprint? GeneratedSource { get; init; }

    /// <summary>Gets the fingerprint of the realization and provenance.</summary>
    public required GenerationReportFingerprint Realization { get; init; }

    /// <summary>Gets the fingerprint of the represented declarations, or null when the document is not verified.</summary>
    public GenerationReportFingerprint? Semantic { get; init; }
}

/// <summary>
/// A realization and provenance report for a document another generator printed. Schema 0.x is a preview and may change
/// between minor versions.
/// </summary>
public sealed record PrintedDocumentReport
{
    /// <summary>The preview schema version of reports for printed documents in major.minor form.</summary>
    public const string CurrentSchemaVersion = "0.5";

    /// <summary>The link basis that says the caller stated which declaration represents each fact.</summary>
    public const string CallerStatedLinkBasis = "callerStated";

    /// <summary>Gets the schema name.</summary>
    public string Schema => GenerationReport.SchemaName;

    /// <summary>Gets the schema version.</summary>
    public string SchemaVersion => CurrentSchemaVersion;

    /// <summary>Gets who vouches for the links from facts to declarations. Generation only checks that each target exists once.</summary>
    public string LinkBasis => CallerStatedLinkBasis;

    /// <summary>Gets the adapter run entries.</summary>
    public ImmutableArray<GenerationReportAdapter> Adapters { get; init; } = [];

    /// <summary>Gets the fact roster.</summary>
    public ImmutableArray<GenerationReportFact> Facts { get; init; } = [];

    /// <summary>Gets the fingerprints embedded in the document.</summary>
    public required PrintedDocumentReportFingerprints Fingerprints { get; init; }

    /// <summary>Gets the represented declarations. Empty when the document is not verified or has no declarations.</summary>
    public ImmutableArray<GenerationReportMeaning> Meaning { get; init; } = [];

    /// <summary>Gets the canonical diagnostic observations.</summary>
    public ImmutableArray<GenerationReportObservation> Observations { get; init; } = [];

    /// <summary>
    /// Gets the verified syntax that <see cref="Meaning"/> does not carry. Empty when the document is not verified or
    /// nothing is omitted.
    /// </summary>
    public ImmutableArray<GenerationReportOmission> Omissions { get; init; } = [];

    /// <summary>Gets the referenced projects.</summary>
    public ImmutableArray<GenerationReportProject> Projects { get; init; } = [];
}

/// <summary>Represents the report for a printed document, or the reasons it was refused.</summary>
public sealed record PrintedDocumentReportResult
{
    /// <summary>Gets the canonical report, or null when emission was refused.</summary>
    public PrintedDocumentReport? Report { get; init; }

    /// <summary>Gets the RFC 8785 canonical UTF-8 bytes, empty when emission was refused.</summary>
    public ImmutableArray<byte> CanonicalBytes { get; init; } = [];

    /// <summary>Gets the detached fingerprint of the canonical bytes, or null when emission was refused.</summary>
    public GenerationReportFingerprint? ReportBytes { get; init; }

    /// <summary>Gets the detached package versions used to verify the document and write the report.</summary>
    public required GenerationReportProducer Producer { get; init; }

    /// <summary>Gets the reasons report emission was refused.</summary>
    public ImmutableArray<GenerationDiagnostic> Refusals { get; init; } = [];

    /// <summary>
    /// Gets the display text of the observations. The JSON does not include it. Before you share it, redact host paths,
    /// secrets, tokens and tenant names.
    /// </summary>
    public ImmutableArray<GenerationReportMessage> Presentation { get; init; } = [];
}
