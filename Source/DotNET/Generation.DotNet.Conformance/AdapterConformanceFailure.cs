// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.Conformance;

/// <summary>
/// Describes one problem found by a conformance run.
/// </summary>
public sealed record AdapterConformanceFailure
{
    /// <summary>
    /// Gets the affected fixture name, or <see langword="null"/> for a failure that concerns the whole run.
    /// </summary>
    public string? Fixture { get; init; }

    /// <summary>
    /// Gets the kind of problem found.
    /// </summary>
    public required AdapterConformanceFailureKind Kind { get; init; }

    /// <summary>
    /// Gets a description of what failed and where.
    /// </summary>
    public required string Message { get; init; }
}
