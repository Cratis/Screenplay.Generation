// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;

namespace Cratis.Screenplay.Generation;

/// <summary>
/// Represents what a report says about a verified application.
/// </summary>
/// <param name="Entries">The meaning entries.</param>
/// <param name="Ids">The meaning identity of each projected syntax node, by reference.</param>
/// <param name="Omissions">The syntax the meaning does not carry.</param>
/// <param name="Declarations">Every represented declaration and every declaration that is omitted as a whole.</param>
/// <param name="HasInvalidIdentifier">Whether a represented declaration has a name that is not an identifier.</param>
internal sealed record GenerationReportProjection(
    ImmutableArray<GenerationReportMeaning> Entries,
    IReadOnlyDictionary<object, string> Ids,
    ImmutableArray<GenerationReportOmission> Omissions,
    ImmutableArray<GenerationReportDeclaration> Declarations,
    bool HasInvalidIdentifier)
{
    /// <summary>
    /// Gets the projection of a document that is not verified.
    /// </summary>
    public static GenerationReportProjection Unverified { get; } = new([], new Dictionary<object, string>(), [], [], false);
}
