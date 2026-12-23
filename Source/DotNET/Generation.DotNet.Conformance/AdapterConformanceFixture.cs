// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;

namespace Cratis.Screenplay.Generation.DotNet.Conformance;

/// <summary>
/// Describes a source application and the model the adapter roster must generate from it.
/// </summary>
public sealed record AdapterConformanceFixture
{
    /// <summary>
    /// Gets the fixture name used in failures. Use a nonempty name that is unique within the run.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Gets the source projects to analyze. Use <see cref="AdapterConformanceProject"/> or supply projects from your own host.
    /// </summary>
    public required ImmutableArray<DotNetProjectCompilation> Projects { get; init; }

    /// <summary>
    /// Gets the domain to pass to generation. It must match the domain in <see cref="ExpectedScreenplay"/>.
    /// </summary>
    public required string Domain { get; init; }

    /// <summary>
    /// Gets the Screenplay source for the expected model. The kit compares the compiled model and diagnostics for omitted declarations, not the text.
    /// </summary>
    /// <remarks>
    /// The comparison ignores file references, authoring-only descriptions, documentation and compliance reasons, source maps and locations, and the top-level model revision.
    /// It matches generated identities by structure, not by assigned value. Changes inside an omitted declaration can escape
    /// detection if its diagnostic and identifying text stay the same.
    /// </remarks>
    public required string ExpectedScreenplay { get; init; }

    /// <summary>
    /// Gets the codes that must be reported, including codes for unsupported behavior. Other warnings and errors fail the fixture.
    /// </summary>
    public ImmutableArray<string> ExpectedDiagnostics { get; init; } = [];

    /// <summary>
    /// Gets the analysis options to pass to the adapters in this fixture.
    /// </summary>
    public DotNetAdapterOptions AdapterOptions { get; init; } = new();
}
