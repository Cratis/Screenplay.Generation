// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;

namespace Cratis.Screenplay.Generation;

/// <summary>Reserved for options controlling generation report projection.</summary>
public sealed record GenerationReportOptions;

/// <summary>Identifies producing package versions outside the canonical report bytes.</summary>
public sealed record GenerationReportProducer
{
    /// <summary>Gets the Generation package version without build metadata.</summary>
    public required string Generation { get; init; }

    /// <summary>Gets the Screenplay package version without build metadata.</summary>
    public required string Screenplay { get; init; }
}

/// <summary>Returns the generated definition and either a report or refusals. Report equality is byte-for-byte equality of <see cref="CanonicalBytes"/>, not record equality.</summary>
public sealed record GenerationReportResult
{
    /// <summary>Gets the same definition returned by generation without a report.</summary>
    public required GeneratedScreenplayDefinition Definition { get; init; }

    /// <summary>Gets the canonical report, or <see langword="null"/> when emission was refused.</summary>
    public GenerationReport? Report { get; init; }

    /// <summary>Gets the canonical UTF-8 JSON bytes, empty if emission was refused.</summary>
    public ImmutableArray<byte> CanonicalBytes { get; init; } = [];

    /// <summary>Gets the detached fingerprint of the canonical report bytes, if emitted.</summary>
    public GenerationReportFingerprint? ReportBytes { get; init; }

    /// <summary>Gets the detached producer versions.</summary>
    public required GenerationReportProducer Producer { get; init; }

    /// <summary>Gets the reasons report emission was refused.</summary>
    public ImmutableArray<GenerationDiagnostic> Refusals { get; init; } = [];
}
