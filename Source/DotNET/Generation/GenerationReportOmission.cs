// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation;

/// <summary>
/// Verified syntax that the represented meaning does not carry. An omission records presence, not content,
/// and says nothing about the disposition of any fact.
/// </summary>
public sealed record GenerationReportOmission
{
    /// <summary>Gets the identity of the omission: the declaration, followed by <c>#</c> and the part when only a part is omitted.</summary>
    public string Id => Part is null ? Declaration : $"{Declaration}#{Part}";

    /// <summary>Gets the meaning id of the owning declaration, or the id of a declaration that has no meaning entry.</summary>
    public required string Declaration { get; init; }

    /// <summary>Gets the wire name of the kind of the declaration.</summary>
    public required string Kind { get; init; }

    /// <summary>Gets the name of the omitted part of the declaration, or null when the whole declaration is omitted.</summary>
    public string? Part { get; init; }
}
