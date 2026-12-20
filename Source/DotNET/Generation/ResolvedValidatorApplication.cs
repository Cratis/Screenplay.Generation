// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation;

/// <summary>One distinct proved application together with the rules and evidence that establish it.</summary>
public sealed record ResolvedValidatorApplicationVariant
{
    /// <summary>Gets the application definition.</summary>
    public required ValidatorApplicationDefinition Definition { get; init; }

    /// <summary>Gets the applicable declaration rules in canonical rule identity order.</summary>
    public IReadOnlyList<ValidatorRuleDefinition> Rules { get; init; } = [];

    /// <summary>Gets the canonical supporting fact identities.</summary>
    public IReadOnlyList<FactId> SupportingFacts { get; init; } = [];

    /// <summary>Gets the evidence for the application.</summary>
    public IReadOnlyList<Evidence> Evidence { get; init; } = [];
}

/// <summary>Represents the resolved application of a validator at one entry point.</summary>
public sealed record ResolvedValidatorApplication
{
    /// <summary>Gets the canonical identity of the application.</summary>
    public required string Key { get; init; }

    /// <summary>Gets each distinct variant.</summary>
    public IReadOnlyList<ResolvedValidatorApplicationVariant> Variants { get; init; } = [];

    /// <summary>Gets whether incompatible variants were asserted for this application.</summary>
    public bool IsConflicted => Variants.Count > 1;
}
