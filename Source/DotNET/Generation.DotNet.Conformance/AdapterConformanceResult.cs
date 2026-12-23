// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;

namespace Cratis.Screenplay.Generation.DotNet.Conformance;

/// <summary>
/// Reports the outcome of a conformance run without depending on a test framework.
/// </summary>
public sealed record AdapterConformanceResult
{
    /// <summary>
    /// Gets the number of fixtures whose generated models were compared, whether or not they matched.
    /// </summary>
    public int ComparedFixtures { get; init; }

    /// <summary>
    /// Gets the failures, in fixture and check order, followed by any run-wide coverage failures.
    /// </summary>
    public ImmutableArray<AdapterConformanceFailure> Failures { get; init; } = [];

    /// <summary>
    /// Gets a value indicating whether at least one fixture was compared and there were no failures.
    /// </summary>
    public bool IsConformant => ComparedFixtures > 0 && Failures.IsDefaultOrEmpty;

    /// <summary>
    /// Gets a readable report for an assertion message, with each failure identified by fixture when possible.
    /// </summary>
    public string Report => Failures.IsDefaultOrEmpty
        ? DescribeSuccess()
        : string.Join(Environment.NewLine, Failures.Select(DescribeFailure));

    static string DescribeFailure(AdapterConformanceFailure failure) => failure.Fixture is { } fixture
        ? $"Fixture '{fixture}': {failure.Message}"
        : failure.Message;

    string DescribeSuccess() => IsConformant ? "All compared fixtures conform." : "No fixtures were compared.";
}
