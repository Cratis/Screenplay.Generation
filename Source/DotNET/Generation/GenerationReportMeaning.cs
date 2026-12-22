// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation;

/// <summary>A portable business declaration represented by verified Screenplay syntax.</summary>
public sealed record GenerationReportMeaning
{
    /// <summary>Gets the opaque declaration identity: the kind-qualified name, including its scope when slice-owned, with a content suffix when distinct declarations share that name.</summary>
    public required string Id { get; init; }

    /// <summary>Gets the wire name of the declaration kind.</summary>
    public required string Kind { get; init; }

    /// <summary>Gets the wire name of the owning slice kind, or null for application-level declarations.</summary>
    public string? SliceKind { get; init; }

    /// <summary>Gets the represented definition, without realization details.</summary>
    public required GenerationReportObjectValue Definition { get; init; }
}
