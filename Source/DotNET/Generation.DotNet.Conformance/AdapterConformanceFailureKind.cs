// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.Conformance;

/// <summary>
/// Identifies why an adapter conformance check failed.
/// </summary>
public enum AdapterConformanceFailureKind
{
    /// <summary>No known failure kind was supplied.</summary>
    Unknown = -1,

    /// <summary>The run had no fixtures to compare.</summary>
    NoFixtures = 0,

    /// <summary>The fixture lacks a unique name, a source project, or a valid expected model.</summary>
    InvalidFixture = 1,

    /// <summary>The runner blocked an adapter, for example because the host version is outside its supported range.</summary>
    AdapterRefused = 2,

    /// <summary>No adapter applied to the fixture, or a roster member was never exercised during the run.</summary>
    AdapterNotApplicable = 3,

    /// <summary>An adapter or the generator failed to complete for the fixture.</summary>
    AdapterFailed = 4,

    /// <summary>An expected diagnostic code was not reported.</summary>
    MissingDiagnostic = 5,

    /// <summary>A warning or error was reported with a code the fixture did not expect.</summary>
    UnexpectedDiagnostic = 6,

    /// <summary>The generated Screenplay could not be compiled or its model could not be normalized.</summary>
    InvalidGeneratedModel = 7,

    /// <summary>The two models differ at a path reported in the message.</summary>
    ModelDifference = 8
}
