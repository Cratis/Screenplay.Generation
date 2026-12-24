// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;

namespace Cratis.Screenplay.Generation;

/// <summary>A realization and provenance report. Schema 0.x is a preview and may change between minor versions.</summary>
public sealed record GenerationReport
{
    /// <summary>The name of the generation report schema.</summary>
    public const string SchemaName = "cratis.screenplay.generation.report";

    /// <summary>The current preview schema version in major.minor form.</summary>
    public const string CurrentSchemaVersion = "0.4";

    /// <summary>Gets the schema name.</summary>
    public string Schema => SchemaName;

    /// <summary>Gets the schema version.</summary>
    public string SchemaVersion => CurrentSchemaVersion;

    /// <summary>Gets the adapter run entries.</summary>
    public ImmutableArray<GenerationReportAdapter> Adapters { get; init; } = [];

    /// <summary>Gets the direct and derived fact roster.</summary>
    public ImmutableArray<GenerationReportFact> Facts { get; init; } = [];

    /// <summary>Gets the fingerprints embedded in the document.</summary>
    public required GenerationReportFingerprints Fingerprints { get; init; }

    /// <summary>Gets the represented declarations. Empty when verification failed or the verified application has no declarations.</summary>
    public ImmutableArray<GenerationReportMeaning> Meaning { get; init; } = [];

    /// <summary>Gets the canonical diagnostic observations.</summary>
    public ImmutableArray<GenerationReportObservation> Observations { get; init; } = [];

    /// <summary>
    /// Gets the verified syntax that <see cref="Meaning"/> does not carry. Written whenever the meaning is, and empty
    /// when verification failed. It is not an input to any embedded fingerprint.
    /// </summary>
    public ImmutableArray<GenerationReportOmission> Omissions { get; init; } = [];

    /// <summary>Gets the referenced projects.</summary>
    public ImmutableArray<GenerationReportProject> Projects { get; init; } = [];

    /// <summary>Gets the derivation rules.</summary>
    public ImmutableArray<GenerationReportRule> Rules { get; init; } = [];
}
