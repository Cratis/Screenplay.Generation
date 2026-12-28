// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;

namespace Cratis.Screenplay.Generation;

/// <summary>Links a fact to the declaration in the printed document that represents it.</summary>
public sealed record PrintedDeclarationLink
{
    /// <summary>Gets the id of the fact.</summary>
    public required FactId Fact { get; init; }

    /// <summary>Gets the kind of the declaration as the report writes it, such as <c>command</c> or <c>readModel</c>.</summary>
    public required string Kind { get; init; }

    /// <summary>
    /// Gets the names of the containers of the declaration, outermost first: the module, the features and the slice.
    /// Empty for a declaration at the top of the document, such as a concept, type or policy.
    /// </summary>
    public ImmutableArray<string> Path { get; init; } = [];

    /// <summary>Gets the name of the declaration, exactly as in the document.</summary>
    public required string Name { get; init; }
}

/// <summary>Represents a diagnostic of the generator that printed the document.</summary>
public sealed record PrintedDocumentDiagnostic
{
    /// <summary>
    /// Gets the diagnostic. Its facts and outcome explain what happened to those facts. Lineage is refused, because it
    /// belongs to derivation rules that do not run for a printed document.
    /// </summary>
    public required GenerationDiagnostic Diagnostic { get; init; }

    /// <summary>Gets the stage of the generator that reported the diagnostic.</summary>
    public required GenerationReportStage Stage { get; init; }
}

/// <summary>Represents what another generator read, printed and reported.</summary>
public sealed record PrintedDocumentReportInput
{
    /// <summary>
    /// Gets the exact text of the printed document, or null when the generator printed none. Empty text is a document.
    /// </summary>
    public required string? Source { get; init; }

    /// <summary>Gets the adapter that read the source and contributed the facts.</summary>
    public required AdapterDescriptor Adapter { get; init; }

    /// <summary>
    /// Gets the facts the adapter read. The caller admits them first; the report states that they are admitted.
    /// </summary>
    public ImmutableArray<GenerationFact> Facts { get; init; } = [];

    /// <summary>Gets the diagnostics of the adapter and the generator, without those of verification.</summary>
    public ImmutableArray<PrintedDocumentDiagnostic> Diagnostics { get; init; } = [];

    /// <summary>Gets the links from facts to the declarations that represent them.</summary>
    public ImmutableArray<PrintedDeclarationLink> Links { get; init; } = [];

    /// <summary>Gets the ids of the facts that are only provenance, so that no declaration represents them.</summary>
    public ImmutableArray<FactId> ProvenanceOnly { get; init; } = [];
}
