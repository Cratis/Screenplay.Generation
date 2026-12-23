// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;

namespace Cratis.Screenplay.Generation.DotNet.Conformance;

/// <summary>
/// Runs source adapters over fixtures and compares their generated models with the expected models.
/// </summary>
public static class AdapterConformance
{
    /// <summary>
    /// Checks the fixtures using the loaded Generation.Contracts assembly version. Adapter and fixture faults are reported as failures.
    /// </summary>
    /// <param name="roster">The adapters the fixtures must exercise.</param>
    /// <param name="fixtures">The cases to validate, run, and compare in input order.</param>
    /// <returns>The comparison count and failures.</returns>
    public static AdapterConformanceResult Run(
        IEnumerable<DotNetAdapterRegistration> roster,
        IEnumerable<AdapterConformanceFixture> fixtures) =>
        Run(roster, fixtures, typeof(AdapterDescriptor).Assembly.GetName().Version ?? new Version(0, 0));

    /// <summary>
    /// Checks the fixtures using an explicit host version to verify adapter compatibility. Adapter and fixture faults are reported as failures.
    /// </summary>
    /// <param name="roster">The adapters the fixtures must exercise.</param>
    /// <param name="fixtures">The cases to validate, run, and compare in input order.</param>
    /// <param name="generationContractsVersion">The Generation.Contracts version that the roster must support.</param>
    /// <returns>The comparison count and failures.</returns>
    public static AdapterConformanceResult Run(
        IEnumerable<DotNetAdapterRegistration> roster,
        IEnumerable<AdapterConformanceFixture> fixtures,
        Version generationContractsVersion)
    {
        var cases = fixtures.ToArray();
        if (cases.Length == 0)
        {
            return new()
            {
                Failures = [new() { Kind = AdapterConformanceFailureKind.NoFixtures, Message = "Supply at least one fixture." }]
            };
        }

        var run = new ConformanceRun([.. roster], generationContractsVersion);
        return run.Check(cases);
    }
}
