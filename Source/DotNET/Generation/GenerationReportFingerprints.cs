// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation;

/// <summary>Identifies content using a versioned fingerprint algorithm.</summary>
public sealed record GenerationReportFingerprint
{
    /// <summary>Gets the fingerprint algorithm name.</summary>
    public required string Algorithm { get; init; }

    /// <summary>Gets the algorithm version.</summary>
    public required int Version { get; init; }

    /// <summary>Gets the lowercase hexadecimal fingerprint value.</summary>
    public required string Value { get; init; }
}

/// <summary>Contains the fingerprints carried in a realization report.</summary>
public sealed record GenerationReportFingerprints
{
    /// <summary>Gets the fingerprint of the exact generated source bytes.</summary>
    public required GenerationReportFingerprint GeneratedSource { get; init; }

    /// <summary>Gets the fingerprint of the canonical realization entries.</summary>
    public required GenerationReportFingerprint Realization { get; init; }

    /// <summary>Gets the fingerprint of represented declarations, or null when meaning was not verified or provided.</summary>
    public GenerationReportFingerprint? Semantic { get; init; }
}
