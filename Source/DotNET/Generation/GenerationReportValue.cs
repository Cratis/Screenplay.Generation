// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;

namespace Cratis.Screenplay.Generation;

/// <summary>A value in the canonical definition of a represented declaration.</summary>
public abstract record GenerationReportValue
{
    private protected GenerationReportValue()
    {
    }
}

/// <summary>An object keyed by ordinal member names.</summary>
/// <remarks>Record equality compares the collection by reference, not by contents. Compare fingerprints or canonical bytes to compare meanings.</remarks>
public sealed record GenerationReportObjectValue : GenerationReportValue
{
    /// <summary>Gets the named members of the object.</summary>
    public ImmutableSortedDictionary<string, GenerationReportValue> Members { get; init; } =
        ImmutableSortedDictionary.Create<string, GenerationReportValue>(StringComparer.Ordinal);
}

/// <summary>An array whose order is defined by its declaration kind and member path.</summary>
/// <remarks>Record equality compares the collection by reference, not by contents. Compare fingerprints or canonical bytes to compare meanings.</remarks>
public sealed record GenerationReportArrayValue : GenerationReportValue
{
    /// <summary>Gets the values in the array.</summary>
    public ImmutableArray<GenerationReportValue> Items { get; init; } = [];
}

/// <summary>A JSON string in a represented declaration.</summary>
public sealed record GenerationReportTextValue : GenerationReportValue
{
    /// <summary>Gets the string contents.</summary>
    public required string Value { get; init; }
}

/// <summary>A JSON integer in a represented declaration.</summary>
public sealed record GenerationReportIntegerValue : GenerationReportValue
{
    /// <summary>Gets the integer contents.</summary>
    public required int Value { get; init; }
}

/// <summary>A JSON boolean in a represented declaration.</summary>
public sealed record GenerationReportBooleanValue : GenerationReportValue
{
    /// <summary>Gets the boolean contents.</summary>
    public required bool Value { get; init; }
}
