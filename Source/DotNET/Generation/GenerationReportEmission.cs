// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;

namespace Cratis.Screenplay.Generation;

/// <summary>
/// Represents a written report, or the reasons it was refused.
/// </summary>
/// <param name="Refusals">The reasons report emission was refused.</param>
internal sealed record GenerationReportEmission(ImmutableArray<GenerationDiagnostic> Refusals)
{
    /// <summary>
    /// Gets the canonical report, or null when emission was refused.
    /// </summary>
    public GenerationReport? Report { get; init; }

    /// <summary>
    /// Gets the canonical bytes, empty when emission was refused.
    /// </summary>
    public ImmutableArray<byte> CanonicalBytes { get; init; } = [];

    /// <summary>
    /// Gets the detached fingerprint of the canonical bytes.
    /// </summary>
    public GenerationReportFingerprint? ReportBytes { get; init; }

    /// <summary>
    /// Gets the display text of the observations.
    /// </summary>
    public ImmutableArray<GenerationReportMessage> Presentation { get; init; } = [];
}
