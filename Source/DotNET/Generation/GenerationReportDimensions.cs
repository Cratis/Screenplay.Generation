// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation;

/// <summary>Describes what a fact or observation is about.</summary>
public enum GenerationReportPurpose
{
    /// <summary>The purpose has not been classified.</summary>
    Unknown = -1,

    /// <summary>Portable business semantics.</summary>
    BusinessMeaning = 0,

    /// <summary>How a definition is realized in source or in generation.</summary>
    Realization = 1,

    /// <summary>The operation of the generation pipeline.</summary>
    Operations = 2,

    /// <summary>The applicable purpose is uncertain.</summary>
    Uncertain = 3
}

/// <summary>Describes how generation handled an adapter, fact or observation.</summary>
public enum GenerationReportDisposition
{
    /// <summary>The disposition has not been classified.</summary>
    Unknown = -1,

    /// <summary>Represented at least in part by the generated definition.</summary>
    Represented = 0,

    /// <summary>Retained only in the report.</summary>
    ReportOnly = 1,

    /// <summary>Not represented in the generated definition.</summary>
    NotRepresented = 2,

    /// <summary>Not resolved by generation.</summary>
    Unresolved = 3,

    /// <summary>Rejected before entering generation.</summary>
    Rejected = 4
}

/// <summary>Classifies an observation independently of its purpose and disposition.</summary>
public enum GenerationReportCategory
{
    /// <summary>The category has not been classified.</summary>
    Unknown = -1,

    /// <summary>A confirmed Event Model gap.</summary>
    EventModelGap = 0,

    /// <summary>A finding about realization.</summary>
    Realization = 1,

    /// <summary>A finding about operating the pipeline.</summary>
    Operations = 2,

    /// <summary>A finding not otherwise categorized.</summary>
    Uncertainty = 3
}

/// <summary>Identifies how a fact entered the roster.</summary>
public enum GenerationReportFactOrigin
{
    /// <summary>The origin has not been classified.</summary>
    Unknown = -1,

    /// <summary>Contributed directly by an adapter.</summary>
    Direct = 0,

    /// <summary>Produced by a derivation rule.</summary>
    Derived = 1
}

/// <summary>Identifies the document addressed by a source range.</summary>
public enum GenerationReportDocument
{
    /// <summary>The document has not been classified.</summary>
    Unknown = -1,

    /// <summary>An authored input document.</summary>
    Authored = 0,

    /// <summary>The generated Screenplay document.</summary>
    Generated = 1
}

/// <summary>Identifies the pipeline stage that produced an observation.</summary>
public enum GenerationReportStage
{
    /// <summary>The stage has not been classified.</summary>
    Unknown = -1,

    /// <summary>Adapter applicability probing.</summary>
    Probe = 0,

    /// <summary>Adapter execution.</summary>
    Execution = 1,

    /// <summary>The adapter's completed contribution.</summary>
    Contribution = 2,

    /// <summary>Admission of the adapter contribution.</summary>
    Admission = 3,

    /// <summary>Host or runner diagnostics not attributed to a more specific producer.</summary>
    Host = 4,

    /// <summary>Fact resolution.</summary>
    Resolution = 5,

    /// <summary>Lowering to the Screenplay definition.</summary>
    Lowering = 6,

    /// <summary>Verification of the generated Screenplay document.</summary>
    Verification = 7,

    /// <summary>Calculation of final fact dispositions.</summary>
    Disposition = 8
}
