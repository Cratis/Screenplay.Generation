// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation;

/// <summary>
/// Represents verified syntax that the projected meaning does not carry.
/// </summary>
/// <param name="Declaration">The meaning id of the owning declaration, or the id of a declaration that has no meaning entry.</param>
/// <param name="Kind">The kind of the declaration.</param>
/// <param name="Part">The omitted part of the declaration, or null when the whole declaration is omitted.</param>
internal sealed record GenerationReportOmission(string Declaration, string Kind, string? Part = null)
{
    /// <summary>
    /// Gets the identity of the omission within the document.
    /// </summary>
    public string Id => Part is null ? Declaration : $"{Declaration}#{Part}";
}
