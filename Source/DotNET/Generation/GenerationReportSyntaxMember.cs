// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;
using Cratis.Screenplay.Syntax;

namespace Cratis.Screenplay.Generation;

/// <summary>
/// Represents the classification of one member of a syntax type.
/// </summary>
/// <param name="Name">The name of the member.</param>
/// <param name="Classification">How the meaning treats the member.</param>
internal sealed record GenerationReportSyntaxMember(string Name, GenerationReportSyntaxClassification Classification)
{
    /// <summary>
    /// Gets the fixed name of the member within an omission.
    /// </summary>
    public string Part { get; } = JsonNamingPolicy.CamelCase.ConvertName(Name);

    /// <summary>
    /// Gets whether a node states something in an omitted member.
    /// </summary>
    public Func<SyntaxNode, bool> IsPresent { get; init; } = _ => false;

    /// <summary>
    /// Gets the nodes below the member whose own members are classified as parts of the same declaration.
    /// </summary>
    public Func<SyntaxNode, IEnumerable<SyntaxNode>> Nodes { get; init; } = _ => [];

    /// <summary>
    /// Gets whether the member is an excluded wrapper whose own members are still classified.
    /// </summary>
    public bool IsWrapper { get; init; }

    /// <summary>
    /// Gets the kind of the declarations an omitted member holds, or null when the member is a part of its owner.
    /// </summary>
    public string? DeclarationKind { get; init; }

    /// <summary>
    /// Gets the names of the declarations an omitted member holds.
    /// </summary>
    public Func<SyntaxNode, IEnumerable<string>> DeclarationNames { get; init; } = _ => [];
}
