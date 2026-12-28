// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;

namespace Cratis.Screenplay.Generation;

/// <summary>Identifies a versioned adapter or derivation rule.</summary>
public sealed record GenerationReportIdentity
{
    /// <summary>Gets the producer identity.</summary>
    public required string Id { get; init; }

    /// <summary>Gets the producer version.</summary>
    public required string Version { get; init; }
}

/// <summary>Identifies the adapter, rule or stage that produced a fact or observation.</summary>
public sealed record GenerationReportProducerReference
{
    /// <summary>Gets the adapter identity, if attributed to an adapter.</summary>
    public GenerationReportIdentity? Adapter { get; init; }

    /// <summary>Gets the rule identity, if attributed to a derivation rule.</summary>
    public GenerationReportIdentity? Rule { get; init; }

    /// <summary>Gets the pipeline stage, if attributed to a stage.</summary>
    public GenerationReportStage? Stage { get; init; }
}

/// <summary>Identifies an authored file by a portable project and path.</summary>
public sealed record GenerationReportFile
{
    /// <summary>Gets the project identity.</summary>
    public required string Project { get; init; }

    /// <summary>Gets the portable project-relative path.</summary>
    public required string Path { get; init; }
}

/// <summary>Locates evidence or an observation without a display path.</summary>
public sealed record GenerationReportSourceRange
{
    /// <summary>Gets the kind of document addressed by this range.</summary>
    public required GenerationReportDocument Document { get; init; }

    /// <summary>Gets the portable file identity, when known for an authored document.</summary>
    public GenerationReportFile? File { get; init; }

    /// <summary>Gets the 1-based start line.</summary>
    public required int StartLine { get; init; }

    /// <summary>Gets the 1-based start column.</summary>
    public required int StartColumn { get; init; }

    /// <summary>Gets the 1-based end line.</summary>
    public required int EndLine { get; init; }

    /// <summary>Gets the 1-based end column.</summary>
    public required int EndColumn { get; init; }
}

/// <summary>Records evidence for a fact or its lineage without explanatory prose.</summary>
public sealed record GenerationReportEvidence
{
    /// <summary>Gets the adapter that supplied the evidence.</summary>
    public required GenerationReportIdentity Adapter { get; init; }

    /// <summary>Gets the strength of the evidence.</summary>
    public required EvidenceStrength Strength { get; init; }

    /// <summary>Gets the source range, if known.</summary>
    public GenerationReportSourceRange? Source { get; init; }
}

/// <summary>Records evidence used by an adapter probe.</summary>
public sealed record GenerationReportProbeEvidence
{
    /// <summary>Gets the API capability identity, if known.</summary>
    public string? ApiCapability { get; init; }

    /// <summary>Gets the subject identity, if known.</summary>
    public string? Subject { get; init; }

    /// <summary>Gets the source range, if known.</summary>
    public GenerationReportSourceRange? Source { get; init; }
}

/// <summary>Describes an adapter considered by the run.</summary>
public sealed record GenerationReportAdapter
{
    /// <summary>Gets the adapter identity.</summary>
    public required string Id { get; init; }

    /// <summary>Gets the adapter version.</summary>
    public required string Version { get; init; }

    /// <summary>Gets the adapter source language.</summary>
    public required AdapterSourceLanguage SourceLanguage { get; init; }

    /// <summary>Gets the adapter category.</summary>
    public required AdapterCategory Category { get; init; }

    /// <summary>Gets whether the adapter was considered.</summary>
    public bool Considered { get; init; }

    /// <summary>Gets whether the adapter was probed.</summary>
    public bool Probed { get; init; }

    /// <summary>Gets whether the adapter was executed.</summary>
    public bool Executed { get; init; }

    /// <summary>Gets the runner outcome.</summary>
    public required AdapterRunDisposition Outcome { get; init; }

    /// <summary>Gets the report disposition.</summary>
    public required GenerationReportDisposition Disposition { get; init; }

    /// <summary>Gets the probe evidence.</summary>
    public ImmutableArray<GenerationReportProbeEvidence> ProbeEvidence { get; init; } = [];
}

/// <summary>Describes a derivation rule and the roster facts it links.</summary>
public sealed record GenerationReportRule
{
    /// <summary>Gets the rule identity.</summary>
    public required string Id { get; init; }

    /// <summary>Gets the rule version.</summary>
    public required string Version { get; init; }

    /// <summary>Gets the input fact identities.</summary>
    public ImmutableArray<string> Inputs { get; init; } = [];

    /// <summary>Gets the output fact identities.</summary>
    public ImmutableArray<string> Outputs { get; init; } = [];
}

/// <summary>Describes a direct or derived fact in the run roster.</summary>
public sealed record GenerationReportFact
{
    /// <summary>Gets the fact identity.</summary>
    public required string Id { get; init; }

    /// <summary>Gets the subject identity.</summary>
    public required string Subject { get; init; }

    /// <summary>Gets the wire name of the fact family.</summary>
    public required string Family { get; init; }

    /// <summary>Gets whether the fact was contributed or derived.</summary>
    public required GenerationReportFactOrigin Origin { get; init; }

    /// <summary>Gets the purpose of the fact.</summary>
    public required GenerationReportPurpose Purpose { get; init; }

    /// <summary>Gets how the fact was handled.</summary>
    public required GenerationReportDisposition Disposition { get; init; }

    /// <summary>Gets the contributing adapter or derivation rule.</summary>
    public required GenerationReportProducerReference Producer { get; init; }

    /// <summary>Gets the fact evidence.</summary>
    public required GenerationReportEvidence Evidence { get; init; }

    /// <summary>Gets the derivation input identities, written only for derived facts.</summary>
    public ImmutableArray<string> Inputs { get; init; } = [];

    /// <summary>Gets the lineage evidence, written only for derived facts.</summary>
    public ImmutableArray<GenerationReportEvidence> LineageEvidence { get; init; } = [];

    /// <summary>Gets the portable relative files that realize the fact.</summary>
    public ImmutableArray<string> RealizationFiles { get; init; } = [];

    /// <summary>Gets the identity of the meaning entry representing the fact, or null when it links to none.</summary>
    public string? Meaning { get; init; }

    /// <summary>
    /// Gets the identity of the omission of the declaration representing the fact, or null when it links to none.
    /// Only a report for a document another generator printed has it.
    /// </summary>
    public string? Omission { get; init; }
}

/// <summary>Describes the lineage of an observation associated with a derivation.</summary>
public sealed record GenerationReportLineage
{
    /// <summary>Gets the producing rule.</summary>
    public required GenerationReportIdentity Rule { get; init; }

    /// <summary>Gets the lineage input fact identities.</summary>
    public ImmutableArray<string> Inputs { get; init; } = [];

    /// <summary>Gets the lineage evidence.</summary>
    public ImmutableArray<GenerationReportEvidence> Evidence { get; init; } = [];
}

/// <summary>Describes a generation diagnostic without prose or host paths.</summary>
public sealed record GenerationReportObservation
{
    /// <summary>Gets the fingerprint of the observation content without this identity.</summary>
    public required string Id { get; init; }

    /// <summary>Gets the diagnostic code.</summary>
    public required string Code { get; init; }

    /// <summary>Gets the diagnostic severity.</summary>
    public required GenerationDiagnosticSeverity Severity { get; init; }

    /// <summary>Gets the diagnostic outcome, if specified.</summary>
    public GenerationDiagnosticOutcome? Outcome { get; init; }

    /// <summary>Gets the purpose of the observation.</summary>
    public required GenerationReportPurpose Purpose { get; init; }

    /// <summary>Gets the category of the observation.</summary>
    public required GenerationReportCategory Category { get; init; }

    /// <summary>Gets how the observation is reflected in the generated definition.</summary>
    public required GenerationReportDisposition Disposition { get; init; }

    /// <summary>Gets the adapter and stage, rule, or pipeline stage that raised the observation.</summary>
    public required GenerationReportProducerReference Producer { get; init; }

    /// <summary>Gets the directly linked fact identities.</summary>
    public ImmutableArray<string> Facts { get; init; } = [];

    /// <summary>Gets the lineage, if available.</summary>
    public GenerationReportLineage? Lineage { get; init; }

    /// <summary>Gets the subject identity, if available.</summary>
    public string? Subject { get; init; }

    /// <summary>Gets the source range, if known.</summary>
    public GenerationReportSourceRange? Source { get; init; }
}

/// <summary>Identifies a project referenced by a report source range.</summary>
public sealed record GenerationReportProject
{
    /// <summary>Gets the project identity.</summary>
    public required string Id { get; init; }
}
