// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;

namespace Cratis.Screenplay.Generation;

internal static partial class GenerationFactSemanticKey
{
    public static string? For(GenerationFact fact) => fact switch
    {
        BackendScopeFact scope => Structural.SemanticKey("backend-scope", Structural.BackendScope(scope.Definition)),
        ArtifactFact artifact => Artifact(artifact.Definition),
        ArtifactPlacementFact placement => Placement(placement.Artifact, placement.Placement),
        ArtifactDeclarationFact declaration => ArtifactDeclaration(declaration.Definition),
        ArtifactMemberDeclarationFact member => ArtifactMemberDeclaration(member.Definition),
        _ => GranularKey(fact)
    };

    public static string Artifact(ArtifactDefinition definition) =>
        Structural.SemanticKey("artifact", Structural.Artifact(definition));

    public static string ArtifactDeclaration(ArtifactDeclarationDefinition definition) =>
        Structural.SemanticKey("artifact-declaration", Structural.ArtifactDeclaration(definition));

    public static string ArtifactMemberDeclaration(ArtifactMemberDeclarationDefinition definition) =>
        Structural.SemanticKey("artifact-member-declaration", Structural.ArtifactMemberDeclaration(definition));

    public static string ArtifactMemberTypeUse(ArtifactMemberTypeUseDefinition definition) =>
        Structural.SemanticKey("artifact-member-type-use", Structural.ArtifactMemberTypeUse(definition));

    public static string TypeUseBinding(TypeUseBindingDefinition definition) =>
        Structural.SemanticKey("type-use-binding", Structural.TypeUseBinding(definition));

    public static string ArtifactMemberRole(ArtifactMemberRoleDefinition definition) =>
        Structural.SemanticKey("artifact-member-role", Structural.ArtifactMemberRole(definition));

    public static string Placement(ArtifactKey artifact, ArtifactPlacement placement) =>
        Structural.SemanticKey("placement", Structural.ArtifactKey(artifact), Structural.Placement(placement));

    public static string Relationship(RelationshipDefinition definition) =>
        Structural.SemanticKey("relationship", Structural.Relationship(definition));

    public static string ProductionMapping(ProductionMappingDefinition definition) =>
        Structural.SemanticKey("production-mapping", Structural.ProductionMapping(definition));

    public static string ConceptRepresentation(ConceptRepresentationDefinition definition) =>
        Structural.SemanticKey("concept-representation", Structural.ConceptRepresentation(definition));

    public static string ConceptAttribute(ConceptAttributeDefinition definition) =>
        Structural.SemanticKey("concept-attribute", Structural.ConceptAttribute(definition));

    public static string ConceptValidationRule(ConceptValidationRuleDefinition definition) =>
        Structural.SemanticKey("concept-validation-rule", Structural.ConceptValidationRule(definition));

    public static string ValidatorApplication(ValidatorApplicationDefinition definition) =>
        Structural.SemanticKey("validator-application", Structural.ValidatorApplication(definition));

    public static string SpecificationScenario(SpecificationScenarioDefinition definition) =>
        Structural.SemanticKey("specification-scenario", Structural.SpecificationScenario(definition));

    public static string SpecificationStep(SpecificationStepDefinition definition) =>
        Structural.SemanticKey("specification-step", Structural.SpecificationStep(definition));

    public static string SpecificationValue(SpecificationValueDefinition definition) =>
        Structural.SemanticKey("specification-value", Structural.SpecificationValue(definition));
}

internal sealed record ScreenplayLoweringCoverage
{
    public static ScreenplayLoweringCoverage Empty { get; } = new();

    public ImmutableHashSet<string> Lowered { get; init; } = ImmutableHashSet<string>.Empty.WithComparer(StringComparer.Ordinal);

    public ImmutableHashSet<string> Conflicted { get; init; } = ImmutableHashSet<string>.Empty.WithComparer(StringComparer.Ordinal);

    public ImmutableDictionary<string, ImmutableArray<GenerationDiagnostic>> Diagnostics { get; init; } =
        ImmutableDictionary<string, ImmutableArray<GenerationDiagnostic>>.Empty.WithComparers(StringComparer.Ordinal);

    /// <summary>Gets the keys of the declarations each lowered key contributed to.</summary>
    public ImmutableDictionary<string, ImmutableArray<string>> Declarations { get; init; } =
        ImmutableDictionary<string, ImmutableArray<string>>.Empty.WithComparers(StringComparer.Ordinal);

    /// <summary>Gets the artifact each declaration's member type refers to in the printed document.</summary>
    public ImmutableHashSet<(string Declaration, string Member, ArtifactKey Target)> TypeTargets { get; init; } = [];

    /// <summary>Gets the members each declaration prints as an identifier or key.</summary>
    public ImmutableHashSet<(string Declaration, string Member)> Identifiers { get; init; } = [];

    /// <summary>Gets the syntax node emitted for each declaration key.</summary>
    public ImmutableDictionary<string, object> Syntax { get; init; } = ImmutableDictionary<string, object>.Empty.WithComparers(StringComparer.Ordinal);
}

internal sealed class ScreenplayLoweringCoverageBuilder
{
    readonly Dictionary<string, List<GenerationDiagnostic>> _diagnostics = [with(StringComparer.Ordinal)];
    readonly HashSet<string> _lowered = [with(StringComparer.Ordinal)];
    readonly HashSet<string> _conflicted = [with(StringComparer.Ordinal)];
    readonly Dictionary<string, HashSet<string>> _declarations = [with(StringComparer.Ordinal)];
    readonly Dictionary<string, object> _syntax = [with(StringComparer.Ordinal)];
    readonly HashSet<(string Declaration, string Member, ArtifactKey Target)> _typeTargets = [];
    readonly HashSet<(string Declaration, string Member)> _identifiers = [];

    public bool HasOutcome(string key) => _lowered.Contains(key) || _diagnostics.ContainsKey(key);

    public void Lowered(string key) => _lowered.Add(key);

    public void Lowered(string key, string declaration)
    {
        Lowered(key);
        if (!_declarations.TryGetValue(key, out var declarations))
        {
            declarations = [with(StringComparer.Ordinal)];
            _declarations.Add(key, declarations);
        }

        declarations.Add(declaration);
    }

    public void Declared(string declaration, object syntax) => _syntax[declaration] = syntax;

    public void Printed(string declaration, string member, ArtifactKey? typeTarget, bool asIdentifier)
    {
        if (typeTarget is not null)
        {
            _typeTargets.Add((declaration, member, typeTarget));
        }

        if (asIdentifier)
        {
            _identifiers.Add((declaration, member));
        }
    }

    public void Omitted(string key, GenerationDiagnostic diagnostic) => AddDiagnostic(key, diagnostic);

    public void Conflicted(string key, GenerationDiagnostic diagnostic)
    {
        _conflicted.Add(key);
        AddDiagnostic(key, diagnostic);
    }

    public ScreenplayLoweringCoverage Build() => new()
    {
        Lowered = _lowered.ToImmutableHashSet(StringComparer.Ordinal),
        Conflicted = _conflicted.ToImmutableHashSet(StringComparer.Ordinal),
        Diagnostics = _diagnostics.ToImmutableDictionary(
            item => item.Key,
            item => item.Value
                .GroupBy(Canonical.Diagnostic, StringComparer.Ordinal)
                .OrderBy(group => group.Key, StringComparer.Ordinal)
                .Select(group => group.First())
                .ToImmutableArray(),
            StringComparer.Ordinal),
        Declarations = _declarations.ToImmutableDictionary(
            item => item.Key,
            item => item.Value.Order(StringComparer.Ordinal).ToImmutableArray(),
            StringComparer.Ordinal),
        Syntax = _syntax.ToImmutableDictionary(StringComparer.Ordinal),
        TypeTargets = [.. _typeTargets],
        Identifiers = [.. _identifiers]
    };

    void AddDiagnostic(string key, GenerationDiagnostic diagnostic)
    {
        if (!_diagnostics.TryGetValue(key, out var diagnostics))
        {
            diagnostics = [];
            _diagnostics.Add(key, diagnostics);
        }

        diagnostics.Add(diagnostic);
    }
}
