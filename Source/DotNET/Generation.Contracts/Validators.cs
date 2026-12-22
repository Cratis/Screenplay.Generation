// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json.Serialization;

namespace Cratis.Screenplay.Generation;

/// <summary>Identifies the neutral semantics proved for a validator rule.</summary>
public enum ValidatorRuleKind
{
    /// <summary>The rule semantics are unknown or unsupported.</summary>
    Unknown = -1,

    /// <summary>A named predicate whose logic is not expressed in the source-neutral facts.</summary>
    NamedPredicate = 0
}

/// <summary>Describes one rule belonging to a validator declaration.</summary>
public sealed record ValidatorRuleDefinition
{
    /// <summary>Gets the stable identity of the rule within its validator.</summary>
    public required string RuleIdentity { get; init; }

    /// <summary>Gets the member validated by the rule, or null for the whole target.</summary>
    public string? Member { get; init; }

    /// <summary>Gets the rule's neutral kind.</summary>
    public required ValidatorRuleKind Kind { get; init; }

    /// <summary>Gets the name of the predicate, when known.</summary>
    public string? Predicate { get; init; }

    /// <summary>Gets the optional failure message.</summary>
    public string? Message { get; init; }

    /// <summary>Gets the optional file containing the rule implementation.</summary>
    public string? ImplementationFile { get; init; }
}

/// <summary>Describes a validator independently of its targets and activation.</summary>
public sealed record ValidatorDeclarationDefinition
{
    /// <summary>Gets the validator's source subject.</summary>
    public required SubjectId Validator { get; init; }

    /// <summary>Gets the normalized, ordinal validation library key.</summary>
    public required string Library { get; init; }

    /// <summary>Gets the normalized visibility key understood by the library's activation policy.</summary>
    public required string Visibility { get; init; }

    /// <summary>Gets the rules proved on the validator.</summary>
    public required IReadOnlyList<ValidatorRuleDefinition> Rules { get; init; }
}

/// <summary>Establishes a validator declaration on the validator's subject.</summary>
public sealed record ValidatorDeclarationFact : GenerationFact
{
    /// <summary>Gets the validator declaration.</summary>
    public required ValidatorDeclarationDefinition Definition { get; init; }
}

/// <summary>Describes a validator's applicability to an artifact, independently of activation.</summary>
public sealed record ValidatorApplicabilityDefinition
{
    /// <summary>Gets the validator's source subject.</summary>
    public required SubjectId Validator { get; init; }

    /// <summary>Gets the exact artifact the validator can validate.</summary>
    public required ArtifactKey Target { get; init; }
}

/// <summary>Establishes applicability on the validator's subject.</summary>
public sealed record ValidatorApplicabilityFact : GenerationFact
{
    /// <summary>Gets the proved applicability.</summary>
    public required ValidatorApplicabilityDefinition Definition { get; init; }
}

/// <summary>Describes unconditional validation activation at one exact entry point.</summary>
public sealed record ValidationActivationDefinition
{
    /// <summary>Gets the exact entry point's method subject.</summary>
    public required SubjectId EntryPoint { get; init; }

    /// <summary>Gets the normalized, ordinal validation library key.</summary>
    public required string Library { get; init; }

    /// <summary>Gets the normalized validator visibility keys admitted by activation.</summary>
    public required IReadOnlyList<string> Visibilities { get; init; }
}

/// <summary>Establishes validation activation on the exact entry point's subject.</summary>
public sealed record ValidationActivationFact : GenerationFact
{
    /// <summary>Gets the proved activation.</summary>
    public required ValidationActivationDefinition Definition { get; init; }
}

/// <summary>Describes a proved application of one validator to an artifact at an exact entry point.</summary>
public sealed record ValidatorApplicationDefinition
{
    /// <summary>Gets the applied validator's source subject.</summary>
    public required SubjectId Validator { get; init; }

    /// <summary>Gets the exact artifact validated by the application.</summary>
    public required ArtifactKey Target { get; init; }

    /// <summary>Gets the exact entry point's method subject.</summary>
    public required SubjectId EntryPoint { get; init; }

    /// <summary>Gets the identities of the applicable declaration rules.</summary>
    public required IReadOnlyList<string> RuleIdentities { get; init; }
}

/// <summary>A validator application derived by Generation only; adapters must not emit it.</summary>
public sealed record ValidatorApplicationFact : GenerationFact
{
    /// <summary>Gets the derived application.</summary>
    public required ValidatorApplicationDefinition Definition { get; init; }
}
