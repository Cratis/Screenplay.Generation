// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation;

/// <summary>
/// Resolves adapter contributions into one deterministic semantic application graph.
/// </summary>
public sealed class GenerationResolver
{
    /// <summary>
    /// Resolves the supplied adapter contributions.
    /// </summary>
    /// <param name="contributions">The adapter contributions to resolve.</param>
    /// <returns>The resolved application graph.</returns>
    public ResolvedApplicationGraph Resolve(IEnumerable<AdapterContribution> contributions)
    {
        var orderedContributions = contributions
            .OrderBy(_ => _.Adapter.Id, StringComparer.Ordinal)
            .ThenBy(_ => _.Adapter.Version, StringComparer.Ordinal)
            .ToArray();
        var effective = EffectiveGenerationInputs.FromContributions(orderedContributions);
        var diagnostics = orderedContributions.SelectMany(_ => _.Diagnostics).Concat(effective.Diagnostics);
        var bindingFacts = effective.BindingFacts.ToArray();
        var validatorRules = bindingFacts.Any(fact => fact is ValidatorDeclarationFact or ValidatorApplicabilityFact or ValidationActivationFact or ValidatorApplicationFact)
            ? GenerationFactDerivation.Derive(effective)
            : new GenerationDerivationSnapshot();
        diagnostics = diagnostics.Concat(validatorRules.Rules.Where(rule => rule.Rule == ValidatorApplicationDerivation.Rule).SelectMany(rule => rule.Diagnostics));

        return ResolveFacts(bindingFacts.Where(fact => fact is not ValidatorApplicationFact), diagnostics, effective.OmittedFacts, effective.BlockingFacts, validatorRules.Facts);
    }

    internal ResolvedApplicationGraph ResolveFacts(
        IEnumerable<GenerationFact> contributedFacts,
        IEnumerable<GenerationDiagnostic> contributedDiagnostics,
        IEnumerable<GenerationFact>? eligibilityOmittedFacts = null,
        IEnumerable<GenerationFact>? blockingFacts = null,
        IEnumerable<GenerationFactRecord>? derivedFacts = null)
    {
        var diagnostics = contributedDiagnostics.ToList();
        var discriminatorValidation = GenerationFactDiscriminatorValidator.Validate(contributedFacts);
        var facts = discriminatorValidation.Facts;
        diagnostics.AddRange(discriminatorValidation.Diagnostics);
        var backendScopes = BackendScopeFactResolver.Resolve(facts);
        facts = BackendScopeFactResolver.ValidFacts(facts, diagnostics);

        diagnostics.AddRange(ConflictingFactIdentityDiagnostics(WithCollidingOmittedFacts(facts, eligibilityOmittedFacts)));

        var effectiveArtifactFacts = GranularArtifactResolver.Resolve(
            facts,
            [.. discriminatorValidation.RejectedFacts, .. blockingFacts ?? []],
            diagnostics);
        var artifacts = ResolveArtifacts(
            effectiveArtifactFacts,
            [.. facts.Where(fact => fact is ArtifactFact or ArtifactDeclarationFact).Select(GenerationFactInstance.Of)],
            diagnostics);
        var conceptRepresentationFacts = facts.OfType<ConceptRepresentationFact>().ToArray();
        diagnostics.AddRange(InvalidConceptFactDiagnostics(conceptRepresentationFacts));
        var conceptRepresentations = ResolveConceptRepresentations(
            conceptRepresentationFacts.Where(_ => _.Subject == _.Definition.Concept),
            diagnostics);
        var conceptAttributeFacts = facts.OfType<ConceptAttributeFact>().ToArray();
        diagnostics.AddRange(InvalidConceptFactDiagnostics(conceptAttributeFacts));
        var conceptAttributes = ResolveConceptAttributes(
            conceptAttributeFacts.Where(_ => _.Subject == _.Definition.Concept),
            diagnostics);
        var conceptValidationRuleFacts = facts.OfType<ConceptValidationRuleFact>().ToArray();
        diagnostics.AddRange(InvalidConceptFactDiagnostics(conceptValidationRuleFacts));
        var conceptValidationRules = ResolveConceptValidationRules(
            conceptValidationRuleFacts.Where(_ => _.Subject == _.Definition.Concept),
            diagnostics);
        var placements = ResolvePlacements(facts.OfType<ArtifactPlacementFact>(), diagnostics);
        var relationships = ResolveRelationships(facts.OfType<RelationshipFact>(), diagnostics);
        var productionMappings = ProductionMappingResolver.Resolve(facts.OfType<ProductionMappingFact>(), diagnostics);
        var specificationFacts = SpecificationFactResolver.Resolve(
            facts.OfType<SpecificationScenarioFact>(),
            facts.OfType<SpecificationStepFact>(),
            facts.OfType<SpecificationValueFact>(),
            diagnostics);
        var conceptOnlyMembers = TypeUseBindingPolicies.Members(facts);
        var omitted = MissingConceptReferences.OmittedBeforeSplitting(artifacts, conceptRepresentations, conceptOnlyMembers);
        var normalization = MixedSlicePlacementNormalization.Apply(placements, artifacts, omitted, facts, diagnostics);
        placements = normalization.Placements;
        var specifications = SpecificationAdmission.Admit(
            specificationFacts,
            artifacts,
            placements,
            relationships,
            conceptRepresentations,
            diagnostics);

        return new()
        {
            ConceptOnlyMembers = conceptOnlyMembers,
            MissingConceptReportingMembers = TypeUseBindingPolicies.ReportingMembers(facts),
            OmittedForMissingConcepts = omitted,
            BackendScopes = backendScopes,
            Artifacts = artifacts,
            ConceptRepresentations = conceptRepresentations,
            ConceptAttributes = conceptAttributes,
            ConceptValidationRules = conceptValidationRules,
            ValidatorApplications = ValidatorApplicationResolver.Resolve(facts, derivedFacts ?? []),
            ValidatorEntryPoints = [.. facts.OfType<EntryPointFact>().Select(fact => fact.Definition)],
            Placements = placements,
            PlacementNormalizations = normalization.Records,
            Relationships = relationships,
            ProductionMappings = productionMappings,
            SpecificationScenarios = specificationFacts.Scenarios,
            SpecificationSteps = specificationFacts.Steps,
            SpecificationValues = specificationFacts.Values,
            Specifications = specifications,
            Diagnostics = [.. diagnostics.OrderBy(Canonical.Diagnostic, StringComparer.Ordinal)]
        };
    }

    static ResolvedArtifact[] ResolveArtifacts(
        IEnumerable<ArtifactFact> facts,
        HashSet<GenerationFactInstance> declarations,
        List<GenerationDiagnostic> diagnostics) =>
        [
            .. facts
            .GroupBy(_ => Structural.ArtifactKey(_.Definition.Key), StringComparer.Ordinal)
            .OrderBy(_ => Canonical.ArtifactKey(_.First().Definition.Key), StringComparer.Ordinal)
            .ThenBy(_ => _.Key, StringComparer.Ordinal)
            .Select(group =>
            {
                var variants = group
                    .GroupBy(_ => Structural.Artifact(_.Definition), StringComparer.Ordinal)
                    .OrderBy(_ => Canonical.Artifact(_.First().Definition), StringComparer.Ordinal)
                    .ThenBy(_ => _.Key, StringComparer.Ordinal)
                    .Select(variantGroup =>
                    {
                        var orderedFacts = variantGroup
                            .OrderBy(fact => Canonical.Artifact(fact.Definition), StringComparer.Ordinal)
                            .ThenBy(fact => fact.Id.Value, StringComparer.Ordinal)
                            .ToArray();
                        return new ResolvedArtifactVariant
                        {
                            Definition = orderedFacts[0].Definition,
                            Files =
                            [
                                .. orderedFacts.Select(fact => fact.Definition.File)
                                    .Distinct(StringComparer.Ordinal)
                                    .OrderBy(file => file is null ? 0 : 1)
                                    .ThenBy(file => file, StringComparer.Ordinal)
                            ],
                            SupportingFacts =
                            [
                                .. orderedFacts.Select(fact => fact.Id)
                                    .Distinct()
                                    .OrderBy(id => id.Value, StringComparer.Ordinal)
                            ],
                            Evidence = OrderedEvidence(orderedFacts.Select(fact => fact.Evidence)),
                            DeclarationEvidence = OrderedEvidence(orderedFacts.Where(fact => declarations.Contains(GenerationFactInstance.Of(fact))).Select(fact => fact.Evidence))
                        };
                    })
                    .ToArray();

                var artifact = new ResolvedArtifact
                {
                    Key = variants[0].Definition.Key,
                    Variants = variants
                };

                if (artifact.IsConflicted)
                {
                    diagnostics.Add(ConflictFor(artifact));
                }

                return artifact;
            })
        ];

    static ResolvedConceptRepresentation[] ResolveConceptRepresentations(
        IEnumerable<ConceptRepresentationFact> facts,
        List<GenerationDiagnostic> diagnostics) =>
        [
            .. facts
                .GroupBy(_ => _.Definition.Concept.Value, StringComparer.Ordinal)
                .OrderBy(_ => _.Key, StringComparer.Ordinal)
                .Select(group =>
                {
                    var variants = group
                        .GroupBy(_ => Structural.ConceptRepresentation(_.Definition), StringComparer.Ordinal)
                        .OrderBy(_ => Canonical.ConceptRepresentation(_.First().Definition), StringComparer.Ordinal)
                        .ThenBy(_ => _.Key, StringComparer.Ordinal)
                        .Select(_ => new ResolvedConceptRepresentationVariant
                        {
                            Definition = _.First().Definition,
                            Evidence = OrderedEvidence(_.Select(fact => fact.Evidence))
                        })
                        .ToArray();
                    var representation = new ResolvedConceptRepresentation
                    {
                        Concept = group.First().Definition.Concept,
                        Variants = variants
                    };

                    if (representation.IsConflicted)
                    {
                        diagnostics.Add(ConflictFor(representation));
                    }

                    return representation;
                })
        ];

    static ResolvedConceptAttribute[] ResolveConceptAttributes(
        IEnumerable<ConceptAttributeFact> facts,
        List<GenerationDiagnostic> diagnostics) =>
        [
            .. facts
                .GroupBy(_ => Structural.ConceptAttributeKey(_.Definition), StringComparer.Ordinal)
                .OrderBy(_ => Canonical.ConceptAttributeKey(_.First().Definition), StringComparer.Ordinal)
                .ThenBy(_ => _.Key, StringComparer.Ordinal)
                .Select(group =>
                {
                    var variants = group
                        .GroupBy(_ => Structural.ConceptAttribute(_.Definition), StringComparer.Ordinal)
                        .OrderBy(_ => Canonical.ConceptAttribute(_.First().Definition), StringComparer.Ordinal)
                        .ThenBy(_ => _.Key, StringComparer.Ordinal)
                        .Select(_ => new ResolvedConceptAttributeVariant
                        {
                            Definition = _.First().Definition,
                            Evidence = OrderedEvidence(_.Select(fact => fact.Evidence))
                        })
                        .ToArray();
                    var attribute = new ResolvedConceptAttribute
                    {
                        Concept = group.First().Definition.Concept,
                        Name = group.First().Definition.Name,
                        Variants = variants
                    };

                    if (attribute.IsConflicted)
                    {
                        diagnostics.Add(ConflictFor(attribute));
                    }

                    return attribute;
                })
        ];

    static ResolvedConceptValidationRule[] ResolveConceptValidationRules(
        IEnumerable<ConceptValidationRuleFact> facts,
        List<GenerationDiagnostic> diagnostics) =>
        [
            .. facts
                .GroupBy(_ => Structural.ConceptValidationRuleKey(_.Definition), StringComparer.Ordinal)
                .OrderBy(_ => Canonical.ConceptValidationRuleKey(_.First().Definition), StringComparer.Ordinal)
                .ThenBy(_ => _.Key, StringComparer.Ordinal)
                .Select(group =>
                {
                    var variants = group
                        .GroupBy(_ => Structural.ConceptValidationRule(_.Definition), StringComparer.Ordinal)
                        .OrderBy(_ => Canonical.ConceptValidationRule(_.First().Definition), StringComparer.Ordinal)
                        .ThenBy(_ => _.Key, StringComparer.Ordinal)
                        .Select(variantGroup =>
                        {
                            var orderedFacts = variantGroup
                                .OrderBy(fact => Canonical.ConceptValidationRule(fact.Definition), StringComparer.Ordinal)
                                .ThenBy(fact => fact.Id.Value, StringComparer.Ordinal)
                                .ToArray();
                            return new ResolvedConceptValidationRuleVariant
                            {
                                Definition = orderedFacts[0].Definition,
                                ImplementationFiles =
                                [
                                    .. orderedFacts.Select(fact => fact.Definition.ImplementationFile)
                                        .Distinct(StringComparer.Ordinal)
                                        .OrderBy(file => file is null ? 0 : 1)
                                        .ThenBy(file => file, StringComparer.Ordinal)
                                ],
                                Evidence = OrderedEvidence(orderedFacts.Select(fact => fact.Evidence))
                            };
                        })
                        .ToArray();
                    var rule = new ResolvedConceptValidationRule
                    {
                        Concept = group.First().Definition.Concept,
                        RuleIdentity = group.First().Definition.RuleIdentity,
                        Variants = variants
                    };

                    if (rule.IsConflicted)
                    {
                        diagnostics.Add(ConflictFor(rule));
                    }

                    return rule;
                })
        ];

    static ResolvedArtifactPlacement[] ResolvePlacements(
        IEnumerable<ArtifactPlacementFact> facts,
        List<GenerationDiagnostic> diagnostics) =>
        [
            .. facts
            .GroupBy(_ => Structural.ArtifactKey(_.Artifact), StringComparer.Ordinal)
            .OrderBy(_ => Canonical.ArtifactKey(_.First().Artifact), StringComparer.Ordinal)
            .ThenBy(_ => _.Key, StringComparer.Ordinal)
            .Select(group =>
            {
                var variants = group
                    .GroupBy(_ => MixedSliceFallbackStructure.WithPolicy(Structural.Placement(_.Placement), _.MixedSliceFallback), StringComparer.Ordinal)
                    .OrderBy(_ => Canonical.Placement(_.First().Placement), StringComparer.Ordinal)
                    .ThenBy(_ => _.Key, StringComparer.Ordinal)
                    .Select(_ => new ResolvedArtifactPlacementVariant
                    {
                        Placement = _.First().Placement,
                        MixedSliceFallback = _.OrderBy(fact => fact.Id.Value, StringComparer.Ordinal).First().MixedSliceFallback,
                        Evidence = OrderedEvidence(_.Select(fact => fact.Evidence))
                    })
                    .ToArray();
                var placement = new ResolvedArtifactPlacement
                {
                    Artifact = group.First().Artifact,
                    Variants = variants
                };

                if (placement.IsConflicted)
                {
                    diagnostics.Add(ConflictFor(placement));
                }

                return placement;
            })
        ];

    static ResolvedRelationship[] ResolveRelationships(
        IEnumerable<RelationshipFact> facts,
        List<GenerationDiagnostic> diagnostics) =>
        [
            .. facts
            .GroupBy(_ => Structural.RelationshipKey(_.Definition.Key), StringComparer.Ordinal)
            .OrderBy(_ => Canonical.RelationshipKey(_.First().Definition.Key), StringComparer.Ordinal)
            .ThenBy(_ => _.Key, StringComparer.Ordinal)
            .Select(group =>
            {
                var definitions = group
                    .GroupBy(_ => Structural.Relationship(_.Definition), StringComparer.Ordinal)
                    .OrderBy(_ => Canonical.Relationship(_.First().Definition), StringComparer.Ordinal)
                    .ThenBy(_ => _.Key, StringComparer.Ordinal)
                    .Select(_ => _.First().Definition)
                    .ToArray();
                var relationship = new ResolvedRelationship
                {
                    Key = definitions[0].Key,
                    Definitions = definitions,
                    Evidence = OrderedEvidence(group.Select(_ => _.Evidence))
                };

                if (relationship.IsConflicted)
                {
                    diagnostics.Add(ConflictFor(relationship));
                }

                return relationship;
            })
        ];

    static IEnumerable<GenerationDiagnostic> InvalidConceptFactDiagnostics(IEnumerable<ConceptRepresentationFact> facts) =>
        InvalidConceptFactDiagnostics(facts, "Concept representation fact", _ => _.Definition.Concept);

    static IEnumerable<GenerationDiagnostic> InvalidConceptFactDiagnostics(IEnumerable<ConceptAttributeFact> facts) =>
        InvalidConceptFactDiagnostics(facts, "Concept attribute fact", _ => _.Definition.Concept);

    static IEnumerable<GenerationDiagnostic> InvalidConceptFactDiagnostics(IEnumerable<ConceptValidationRuleFact> facts) =>
        InvalidConceptFactDiagnostics(facts, "Concept validation rule fact", _ => _.Definition.Concept);

    static IEnumerable<GenerationDiagnostic> InvalidConceptFactDiagnostics<TFact>(
        IEnumerable<TFact> facts,
        string factLabel,
        Func<TFact, SubjectId> conceptOf)
        where TFact : GenerationFact =>
        facts
            .Where(_ => _.Subject != conceptOf(_))
            .Select(_ => new GenerationDiagnostic
            {
                Code = GenerationDiagnosticCodes.InvalidConceptFact,
                Severity = GenerationDiagnosticSeverity.Error,
                Outcome = GenerationDiagnosticOutcome.Unsupported,
                Message = $"{factLabel} '{_.Id.Value}' targets '{conceptOf(_).Value}' but asserts subject '{_.Subject.Value}'",
                Facts = [_.Id],
                Source = _.Evidence.Source,
                Subject = _.Subject
            });

    static Evidence[] OrderedEvidence(IEnumerable<Evidence> evidence) =>
        [.. evidence
            .GroupBy(Canonical.Evidence, StringComparer.Ordinal)
            .OrderBy(_ => _.Key, StringComparer.Ordinal)
            .Select(_ => _.First())];

    static IEnumerable<GenerationDiagnostic> ConflictingFactIdentityDiagnostics(IEnumerable<GenerationFact> facts) =>
        facts
            .GroupBy(_ => _.Id.Value, StringComparer.Ordinal)
            .Select(group => new
            {
                Id = group.Key,
                Facts = group.ToArray(),
                Definitions = group.Select(FactDefinition).Distinct(StringComparer.Ordinal).ToArray()
            })
            .Where(_ => _.Definitions.Length > 1)
            .Select(_ => new GenerationDiagnostic
            {
                Code = GenerationDiagnosticCodes.ConflictingFactIdentity,
                Severity = GenerationDiagnosticSeverity.Error,
                Outcome = GenerationDiagnosticOutcome.Conflict,
                Message = $"Fact identity '{_.Id}' was reused for {_.Definitions.Length} different semantic assertions",
                Facts = [new FactId { Value = _.Id }],
                Source = FirstSource(_.Facts.Select(fact => fact.Evidence)),
                Subject = _.Facts.OrderBy(fact => fact.Subject.Value, StringComparer.Ordinal).First().Subject
            });

    static IEnumerable<GenerationFact> WithCollidingOmittedFacts(IEnumerable<GenerationFact> facts, IEnumerable<GenerationFact>? omittedFacts)
    {
        var effective = facts.ToArray();
        var omitted = omittedFacts?.ToArray() ?? [];
        var colliding = effective.Concat(omitted).GroupBy(fact => fact.Id.Value, StringComparer.Ordinal).Where(group => group.Count() > 1).Select(group => group.Key).ToHashSet(StringComparer.Ordinal);
        return effective.Concat(omitted.Where(fact => colliding.Contains(fact.Id.Value)));
    }

    static string FactDefinition(GenerationFact fact) => Structural.FactDefinition(fact);

    static GenerationDiagnostic ConflictFor(ResolvedArtifact artifact) => new()
    {
        Code = GenerationDiagnosticCodes.ConflictingArtifact,
        Severity = GenerationDiagnosticSeverity.Error,
        Outcome = GenerationDiagnosticOutcome.Conflict,
        Message = $"Artifact '{artifact.Key.Subject.Value}' has {artifact.Variants.Count} incompatible {artifact.Key.Kind} definitions",
        Source = FirstSource(artifact.Variants.SelectMany(_ => _.Evidence)),
        Subject = artifact.Key.Subject
    };

    static GenerationDiagnostic ConflictFor(ResolvedConceptRepresentation representation) => new()
    {
        Code = GenerationDiagnosticCodes.ConflictingConceptRepresentation,
        Severity = GenerationDiagnosticSeverity.Error,
        Outcome = GenerationDiagnosticOutcome.Conflict,
        Message = $"Concept '{representation.Concept.Value}' has {representation.Variants.Count} incompatible representations",
        Source = FirstSource(representation.Variants.SelectMany(_ => _.Evidence)),
        Subject = representation.Concept
    };

    static GenerationDiagnostic ConflictFor(ResolvedConceptAttribute attribute) => new()
    {
        Code = GenerationDiagnosticCodes.ConflictingConceptAttribute,
        Severity = GenerationDiagnosticSeverity.Error,
        Outcome = GenerationDiagnosticOutcome.Conflict,
        Message = $"Concept '{attribute.Concept.Value}' has {attribute.Variants.Count} incompatible '{attribute.Name}' attribute definitions",
        Source = FirstSource(attribute.Variants.SelectMany(_ => _.Evidence)),
        Subject = attribute.Concept
    };

    static GenerationDiagnostic ConflictFor(ResolvedConceptValidationRule rule) => new()
    {
        Code = GenerationDiagnosticCodes.ConflictingConceptValidationRule,
        Severity = GenerationDiagnosticSeverity.Error,
        Outcome = GenerationDiagnosticOutcome.Conflict,
        Message = $"Concept '{rule.Concept.Value}' has {rule.Variants.Count} incompatible validation definitions for rule identity '{rule.RuleIdentity}'",
        Source = FirstSource(rule.Variants.SelectMany(_ => _.Evidence)),
        Subject = rule.Concept
    };

    static GenerationDiagnostic ConflictFor(ResolvedArtifactPlacement placement) => new()
    {
        Code = GenerationDiagnosticCodes.ConflictingPlacement,
        Severity = GenerationDiagnosticSeverity.Error,
        Outcome = GenerationDiagnosticOutcome.Conflict,
        Message = $"Artifact '{placement.Artifact.Subject.Value}' has {placement.EffectiveVariants.Count} equally strong incompatible {placement.Artifact.Kind} placements",
        Source = FirstSource(placement.EffectiveVariants.SelectMany(_ => _.Evidence)),
        Subject = placement.Artifact.Subject
    };

    static GenerationDiagnostic ConflictFor(ResolvedRelationship relationship) => new()
    {
        Code = GenerationDiagnosticCodes.ConflictingRelationship,
        Severity = GenerationDiagnosticSeverity.Error,
        Outcome = GenerationDiagnosticOutcome.Conflict,
        Message = $"Relationship '{relationship.Key.Kind}' from '{relationship.Key.Source.Value}' to '{relationship.Key.Target.Value}' has {relationship.Definitions.Count} incompatible definitions",
        Source = FirstSource(relationship.Evidence),
        Subject = relationship.Key.Source
    };

    static SourceRange? FirstSource(IEnumerable<Evidence> evidence) =>
        evidence
            .Where(_ => _.Source is not null)
            .OrderBy(Canonical.Evidence, StringComparer.Ordinal)
            .Select(_ => _.Source)
            .FirstOrDefault();
}
