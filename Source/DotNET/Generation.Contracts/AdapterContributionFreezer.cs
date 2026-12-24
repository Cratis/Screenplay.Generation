// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;

namespace Cratis.Screenplay.Generation;

readonly record struct FactEnvelope(FactId Id, SubjectId Subject, Evidence Evidence, string Path);

internal static partial class AdapterContributionFreezer
{
    public static FrozenAdapterContributionInput Freeze(
        AdapterDescriptor? descriptor,
        AdapterContribution? contribution,
        AdapterContributionAdmissionContext context)
    {
        var frozenDescriptor = FreezeDescriptor(descriptor, context);
        if (contribution is null)
        {
            context.Add(
                AdapterContributionAdmissionDiagnosticCode.MissingRequiredValue,
                "Contribution",
                "The adapter contribution is required");
            return new(
                frozenDescriptor,
                new AdapterIdentity { Id = string.Empty, Version = string.Empty },
                [],
                []);
        }

        var adapter = FreezeIdentity(contribution.Adapter, "Contribution.Adapter", context);
        var facts = FreezeFacts(contribution.Facts, context);
        var diagnostics = FreezeDiagnostics(contribution.Diagnostics, context);
        return new(frozenDescriptor, adapter, facts, diagnostics);
    }

    internal static Evidence FreezeNestedEvidence(Evidence? evidence, string path, AdapterContributionAdmissionContext context) => FreezeEvidence(evidence, path, context);

    internal static ArtifactKey FreezeArtifactKey(ArtifactKey? key, string path, AdapterContributionAdmissionContext context)
    {
        if (key is null)
        {
            context.Missing(path);
            return new ArtifactKey { Subject = new SubjectId { Value = string.Empty }, Kind = ArtifactKind.Unknown };
        }

        return new ArtifactKey { Subject = FreezeSubject(key.Subject, $"{path}.Subject", context), Kind = key.Kind, Scope = BackendScopeFreezer.Key(key.Scope, $"{path}.Scope", context) };
    }

    internal static ImmutableArray<GenerationDiagnostic> FreezeMethodDiagnostics(IReadOnlyList<GenerationDiagnostic>? diagnostics, AdapterContributionAdmissionContext context) => FreezeDiagnostics(diagnostics, context);

    internal static GenerationDiagnostic FreezeMethodDiagnostic(GenerationDiagnostic diagnostic, string path, AdapterContributionAdmissionContext context) => FreezeDiagnostic(diagnostic, path, context);

    internal static AdapterDescriptor FreezeDescriptor(
        AdapterDescriptor? descriptor,
        AdapterContributionAdmissionContext context)
    {
        if (descriptor is null)
        {
            context.Add(
                AdapterContributionAdmissionDiagnosticCode.MissingRequiredValue,
                "Descriptor",
                "The adapter descriptor is required");
            return new AdapterDescriptor
            {
                Identity = new AdapterIdentity { Id = string.Empty, Version = string.Empty },
                SourceLanguage = AdapterSourceLanguage.Unknown,
                Category = AdapterCategory.Unknown
            };
        }

        var range = descriptor.CompatibleGenerationVersions;
        if (range is null)
        {
            context.Add(
                AdapterContributionAdmissionDiagnosticCode.MissingRequiredValue,
                "Descriptor.CompatibleGenerationVersions",
                "The compatible Generation version range is required");
            range = GenerationVersionRange.Any;
        }

        return new AdapterDescriptor
        {
            Identity = FreezeIdentity(descriptor.Identity, "Descriptor.Identity", context),
            SourceLanguage = descriptor.SourceLanguage,
            Category = descriptor.Category,
            CompatibleGenerationVersions = new GenerationVersionRange
            {
                MinimumInclusive = range.MinimumInclusive,
                MaximumExclusive = range.MaximumExclusive
            },
            RequiredHostCapabilities = Canonical(descriptor.RequiredHostCapabilities),
            RequiredApiCapabilities = FreezeApiCapabilities(descriptor.RequiredApiCapabilities, context),
            EmittedFactCapabilities = Canonical(descriptor.EmittedFactCapabilities)
        };
    }

    internal static string StablePathComponent(string? value, string fallback) =>
        AdapterContributionText.IsNormalized(value, false)
            ? value!
            : $"{fallback}:{Convert.ToHexString(System.Text.Encoding.UTF8.GetBytes(value ?? string.Empty))}";

    static ImmutableArray<AdapterApiCapability> FreezeApiCapabilities(
        ImmutableArray<AdapterApiCapability> capabilities,
        AdapterContributionAdmissionContext context)
    {
        if (capabilities.IsDefault)
        {
            return [];
        }

        var frozen = ImmutableArray.CreateBuilder<AdapterApiCapability>();
        for (var index = 0; index < capabilities.Length; index++)
        {
            var capability = capabilities[index];
            if (capability is null)
            {
                context.Missing($"Descriptor.RequiredApiCapabilities[{index}]");
                continue;
            }

            frozen.Add(new AdapterApiCapability { Id = capability.Id ?? string.Empty });
        }

        return [.. frozen.OrderBy(capability => capability.Id, StringComparer.Ordinal)];
    }

    static ImmutableArray<T> Canonical<T>(ImmutableArray<T> values)
        where T : struct, Enum =>
        values.IsDefault
            ? []
            : [.. values.Distinct().OrderBy(value => Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture))];

    static AdapterIdentity FreezeIdentity(
        AdapterIdentity? identity,
        string path,
        AdapterContributionAdmissionContext context)
    {
        if (identity is null)
        {
            context.Add(
                AdapterContributionAdmissionDiagnosticCode.MissingRequiredValue,
                path,
                $"{path} is required");
            return new AdapterIdentity { Id = string.Empty, Version = string.Empty };
        }

        return new AdapterIdentity { Id = identity.Id ?? string.Empty, Version = identity.Version ?? string.Empty };
    }

    static ImmutableArray<GenerationFact> FreezeFacts(
        IReadOnlyList<GenerationFact>? facts,
        AdapterContributionAdmissionContext context)
    {
        if (facts is null)
        {
            context.Add(
                AdapterContributionAdmissionDiagnosticCode.NullRequiredCollection,
                "Contribution.Facts",
                "Contribution.Facts must not be null");
            return [];
        }

        var frozen = ImmutableArray.CreateBuilder<GenerationFact>();
        for (var index = 0; index < facts.Count; index++)
        {
            var fact = facts[index];
            var path = FactPath(fact);
            if (fact is null)
            {
                context.Add(
                    AdapterContributionAdmissionDiagnosticCode.MissingRequiredValue,
                    path,
                    $"{path} is required");
                continue;
            }

            var copy = FreezeFact(fact, path, context);
            if (copy is not null)
            {
                frozen.Add(copy);
            }
        }

        return
        [
            .. frozen
                .OrderBy(fact => fact.Id.Value, StringComparer.Ordinal)
                .ThenBy(fact => fact.Subject.Value, StringComparer.Ordinal)
                .ThenBy(FactFamily)
        ];
    }

    static GenerationFact? FreezeFact(
        GenerationFact fact,
        string path,
        AdapterContributionAdmissionContext context)
    {
        var id = fact.Id is null
            ? MissingFactId(path, context)
            : new FactId { Value = fact.Id.Value ?? string.Empty };
        var subject = FreezeSubject(fact.Subject, $"{path}.Subject", context);
        var evidence = FreezeEvidence(fact.Evidence, $"{path}.Evidence", context);

        var envelope = new FactEnvelope(id, subject, evidence, path);
        return fact switch
        {
            ValidatorApplicationFact => CentrallyDerivedFact(fact, path, context),
            ArtifactFact artifact => new ArtifactFact
            {
                Id = id,
                Subject = subject,
                Evidence = evidence,
                Definition = FreezeArtifactDefinition(artifact.Definition, $"{path}.Definition", context),
                YieldsToConcept = artifact.YieldsToConcept
            },
            ArtifactPlacementFact placement => new ArtifactPlacementFact
            {
                Id = id,
                Subject = subject,
                Evidence = evidence,
                Artifact = FreezeArtifactKey(placement.Artifact, $"{path}.Artifact", context),
                Placement = FreezePlacement(placement.Placement, $"{path}.Placement", context),
                MixedSliceFallback = MixedSliceFallbackAdmission.Freeze(placement.MixedSliceFallback, $"{path}.MixedSliceFallback", context)
            },
            ArtifactSourcePlacementCandidateFact candidate => SourcePlacementCandidateFreezer.Freeze(candidate, envelope, context),
            RelationshipFact relationship => new RelationshipFact
            {
                Id = id,
                Subject = subject,
                Evidence = evidence,
                Definition = FreezeRelationship(relationship.Definition, $"{path}.Definition", context)
            },
            ProductionMappingFact production => new ProductionMappingFact
            {
                Id = id,
                Subject = subject,
                Evidence = evidence,
                Definition = FreezeProductionMapping(production.Definition, $"{path}.Definition", context)
            },
            _ => FreezeConceptFact(fact, envelope, context)
        };
    }

    static GenerationFact? FreezeConceptFact(
        GenerationFact fact,
        FactEnvelope envelope,
        AdapterContributionAdmissionContext context) => fact switch
        {
            ConceptRepresentationFact representation => new ConceptRepresentationFact
            {
                Id = envelope.Id,
                Subject = envelope.Subject,
                Evidence = envelope.Evidence,
                Definition = FreezeConceptRepresentation(representation.Definition, $"{envelope.Path}.Definition", context)
            },
            ConceptAttributeFact attribute => new ConceptAttributeFact
            {
                Id = envelope.Id,
                Subject = envelope.Subject,
                Evidence = envelope.Evidence,
                Definition = FreezeConceptAttribute(attribute.Definition, $"{envelope.Path}.Definition", context)
            },
            ConceptValidationRuleFact validation => new ConceptValidationRuleFact
            {
                Id = envelope.Id,
                Subject = envelope.Subject,
                Evidence = envelope.Evidence,
                Definition = FreezeConceptValidation(validation.Definition, $"{envelope.Path}.Definition", context)
            },
            ValidatorDeclarationFact or ValidatorApplicabilityFact or ValidationActivationFact => FreezeValidatorFact(fact, envelope, context),
            _ => FreezeSpecificationFact(fact, envelope, context)
        };

    static GenerationFact? FreezeSpecificationFact(
        GenerationFact fact,
        FactEnvelope envelope,
        AdapterContributionAdmissionContext context) => fact switch
        {
            SpecificationScenarioFact scenario => new SpecificationScenarioFact
            {
                Id = envelope.Id,
                Subject = envelope.Subject,
                Evidence = envelope.Evidence,
                Definition = FreezeScenario(scenario.Definition, $"{envelope.Path}.Definition", context)
            },
            SpecificationStepFact step => new SpecificationStepFact
            {
                Id = envelope.Id,
                Subject = envelope.Subject,
                Evidence = envelope.Evidence,
                Definition = FreezeStep(step.Definition, $"{envelope.Path}.Definition", context)
            },
            SpecificationValueFact value => new SpecificationValueFact
            {
                Id = envelope.Id,
                Subject = envelope.Subject,
                Evidence = envelope.Evidence,
                Definition = FreezeValue(value.Definition, $"{envelope.Path}.Definition", context)
            },
            _ => FreezeUsageFact(fact, envelope, context)
        };

    static GenerationFact? FreezeUsageFact(
        GenerationFact fact,
        FactEnvelope envelope,
        AdapterContributionAdmissionContext context) => fact switch
        {
            BackendScopeFact scope => new BackendScopeFact
            {
                Id = envelope.Id,
                Subject = envelope.Subject,
                Evidence = envelope.Evidence,
                Definition = BackendScopeFreezer.Definition(scope.Definition, $"{envelope.Path}.Definition", context)
            },
            ArtifactUsageDeclarationFact declaration => new ArtifactUsageDeclarationFact
            {
                Id = envelope.Id,
                Subject = envelope.Subject,
                Evidence = envelope.Evidence,
                Definition = ArtifactUsageFreezer.Declaration(declaration.Definition, $"{envelope.Path}.Definition", context)
            },
            MethodDeclarationExecutionFact execution => new MethodDeclarationExecutionFact
            {
                Id = envelope.Id,
                Subject = envelope.Subject,
                Evidence = envelope.Evidence,
                Definition = DeclarationInputMemberFreezer.Execution(execution.Definition, $"{envelope.Path}.Definition", context)
            },
            TypeUseCompatibilityProjectionFact projection => TypeUseCompatibilityProjectionAdmission.Freeze(projection, envelope, context),
            TypeUseBindingPolicyFact policy => TypeUseBindingPolicyAdmission.Freeze(policy, envelope, context),
            _ => FreezeInputMemberFact(fact, envelope, context)
        };

    static GenerationFact? FreezeInputMemberFact(
        GenerationFact fact,
        FactEnvelope envelope,
        AdapterContributionAdmissionContext context) => fact switch
        {
            DeclarationInputMemberTargetOmittedFact omission => DeclarationInputMemberTargetOmissionAdmission.Freeze(omission, envelope, context),
            DeclarationInputMemberDeclarationFact declaration => new DeclarationInputMemberDeclarationFact
            {
                Id = envelope.Id,
                Subject = envelope.Subject,
                Evidence = envelope.Evidence,
                Definition = DeclarationInputMemberFreezer.Declaration(declaration.Definition, $"{envelope.Path}.Definition", context)
            },
            DeclarationInputMemberTypeUseFact typeUse => new DeclarationInputMemberTypeUseFact
            {
                Id = envelope.Id,
                Subject = envelope.Subject,
                Evidence = envelope.Evidence,
                Definition = DeclarationInputMemberFreezer.TypeUse(typeUse.Definition, $"{envelope.Path}.Definition", context)
            },
            EntryPointInputTransferFact transfer => new EntryPointInputTransferFact
            {
                Id = envelope.Id,
                Subject = envelope.Subject,
                Evidence = envelope.Evidence,
                Definition = DeclarationInputMemberFreezer.Transfer(transfer.Definition, $"{envelope.Path}.Definition", context)
            },
            MethodArtifactUsageFact usage => new MethodArtifactUsageFact
            {
                Id = envelope.Id,
                Subject = envelope.Subject,
                Evidence = envelope.Evidence,
                Definition = ArtifactUsageFreezer.Usage(usage.Definition, $"{envelope.Path}.Definition", context)
            },
            EntryPointFact entry => new EntryPointFact
            {
                Id = envelope.Id,
                Subject = envelope.Subject,
                Evidence = envelope.Evidence,
                Definition = ArtifactUsageFreezer.EntryPoint(entry.Definition, $"{envelope.Path}.Definition", context)
            },
            _ => FreezeGranularFact(fact, envelope, context)
        };

    static GenerationFact? FreezeGranularFact(
        GenerationFact fact,
        FactEnvelope envelope,
        AdapterContributionAdmissionContext context) =>
        GranularFactFreezer.Freeze(fact, envelope, context) ?? FreezeTypeUseOmission(fact, envelope, context);

    static GenerationFact? FreezeTypeUseOmission(
        GenerationFact fact,
        FactEnvelope envelope,
        AdapterContributionAdmissionContext context) => fact switch
        {
            TypeUseTargetOmittedFact omission => GranularFactFreezer.Freeze(omission, envelope, context),
            ArtifactMemberRoleSelectionFact selection => ArtifactMemberRoleSelectionFreezer.Freeze(selection, envelope, context),
            _ => OccurrenceOmissionDiagnosticFreezer.Freeze(fact, envelope, context) ?? DiagnosticIntentFreezer.Freeze(fact, envelope, context) ?? MethodEligibilityFreezer.Freeze(fact, envelope, context) ?? UnsupportedFact(fact, envelope.Path, context)
        };

    static FactId MissingFactId(string path, AdapterContributionAdmissionContext context)
    {
        context.Add(
            AdapterContributionAdmissionDiagnosticCode.MissingRequiredValue,
            $"{path}.Id",
            $"{path}.Id is required");
        return new FactId { Value = string.Empty };
    }

    static GenerationFact? UnsupportedFact(
        GenerationFact fact,
        string path,
        AdapterContributionAdmissionContext context)
    {
        context.Add(
            AdapterContributionAdmissionDiagnosticCode.UnsupportedFactType,
            path,
            $"Fact type '{fact.GetType().FullName}' is not a supported neutral fact family",
            fact.Id,
            fact.Subject);
        return null;
    }

    static ArtifactDefinition FreezeArtifactDefinition(
        ArtifactDefinition? definition,
        string path,
        AdapterContributionAdmissionContext context)
    {
        if (definition is null)
        {
            context.Missing(path);
            return new ArtifactDefinition
            {
                Key = FreezeArtifactKey(null, $"{path}.Key", context),
                Name = string.Empty
            };
        }

        return new ArtifactDefinition
        {
            Key = FreezeArtifactKey(definition.Key, $"{path}.Key", context),
            Name = definition.Name ?? string.Empty,
            Description = definition.Description,
            File = definition.File,
            Properties = FreezeProperties(definition.Properties, $"{path}.Properties", context)
        };
    }

    static ImmutableArray<PropertyDefinition> FreezeProperties(
        IReadOnlyList<PropertyDefinition>? properties,
        string path,
        AdapterContributionAdmissionContext context)
    {
        if (properties is null)
        {
            context.NullCollection(path);
            return [];
        }

        var frozen = ImmutableArray.CreateBuilder<PropertyDefinition>();
        for (var index = 0; index < properties.Count; index++)
        {
            var property = properties[index];
            var itemPath = $"{path}[{index}]";
            if (property is null)
            {
                context.Missing(itemPath);
                continue;
            }

            frozen.Add(new PropertyDefinition
            {
                Name = property.Name ?? string.Empty,
                Type = FreezeType(property.Type, $"{itemPath}.Type", context),
                IsIdentifier = property.IsIdentifier
            });
        }

        return frozen.ToImmutable();
    }

    static TypeReferenceDefinition FreezeType(
        TypeReferenceDefinition? type,
        string path,
        AdapterContributionAdmissionContext context)
    {
        if (type is null)
        {
            context.Missing(path);
            return new TypeReferenceDefinition { Name = string.Empty };
        }

        return new TypeReferenceDefinition
        {
            Name = type.Name ?? string.Empty,
            Subject = type.Subject is null ? null : FreezeSubject(type.Subject, $"{path}.Subject", context),
            TargetArtifactKind = type.TargetArtifactKind,
            Scope = BackendScopeFreezer.Key(type.Scope, $"{path}.Scope", context),
            IsCollection = type.IsCollection,
            IsOptional = type.IsOptional
        };
    }

    static ArtifactPlacement FreezePlacement(
        ArtifactPlacement? placement,
        string path,
        AdapterContributionAdmissionContext context)
    {
        if (placement is null)
        {
            context.Missing(path);
            return new ArtifactPlacement
            {
                Module = string.Empty,
                Slice = string.Empty,
                SliceKind = GenerationSliceKind.Unknown
            };
        }

        return new ArtifactPlacement
        {
            Module = placement.Module ?? string.Empty,
            Features = FreezeStrings(placement.Features, $"{path}.Features", context),
            Slice = placement.Slice ?? string.Empty,
            SliceKind = placement.SliceKind
        };
    }

    static RelationshipDefinition FreezeRelationship(
        RelationshipDefinition? definition,
        string path,
        AdapterContributionAdmissionContext context)
    {
        if (definition is null)
        {
            context.Missing(path);
            return new RelationshipDefinition
            {
                Key = new RelationshipKey
                {
                    Kind = RelationshipKind.Unknown,
                    Source = new SubjectId { Value = string.Empty },
                    Target = new SubjectId { Value = string.Empty }
                }
            };
        }

        return new RelationshipDefinition
        {
            Key = FreezeRelationshipKey(definition.Key, $"{path}.Key", context),
            SourceMember = definition.SourceMember,
            TargetMember = definition.TargetMember,
            IsCollection = definition.IsCollection,
            IsOptional = definition.IsOptional
        };
    }

    static RelationshipKey FreezeRelationshipKey(
        RelationshipKey? key,
        string path,
        AdapterContributionAdmissionContext context)
    {
        if (key is null)
        {
            context.Missing(path);
            key = new RelationshipKey
            {
                Kind = RelationshipKind.Unknown,
                Source = new SubjectId { Value = string.Empty },
                Target = new SubjectId { Value = string.Empty }
            };
        }

        return new RelationshipKey
        {
            Kind = key.Kind,
            Source = FreezeSubject(key.Source, $"{path}.Source", context),
            Target = FreezeSubject(key.Target, $"{path}.Target", context),
            Discriminator = key.Discriminator,
            SourceScope = BackendScopeFreezer.Key(key.SourceScope, $"{path}.SourceScope", context),
            TargetScope = BackendScopeFreezer.Key(key.TargetScope, $"{path}.TargetScope", context)
        };
    }

    static ProductionMappingDefinition FreezeProductionMapping(
        ProductionMappingDefinition? definition,
        string path,
        AdapterContributionAdmissionContext context)
    {
        if (definition is null)
        {
            context.Missing(path);
        }

        return new ProductionMappingDefinition
        {
            Production = definition is null
                ? new RelationshipKey { Kind = RelationshipKind.Unknown, Source = new() { Value = string.Empty }, Target = new() { Value = string.Empty } }
                : FreezeRelationshipKey(definition.Production, $"{path}.Production", context),
            Mappings = definition is null ? [] : FreezePropertyMappings(definition.Mappings, $"{path}.Mappings", context)
        };
    }

    static ImmutableArray<EventPropertyMapping> FreezePropertyMappings(
        IReadOnlyList<EventPropertyMapping>? mappings,
        string path,
        AdapterContributionAdmissionContext context)
    {
        if (mappings is null)
        {
            context.NullCollection(path);
            return [];
        }

        var frozen = ImmutableArray.CreateBuilder<EventPropertyMapping>();
        var index = 0;
        foreach (var mapping in mappings)
        {
            if (mapping is null)
            {
                context.Missing($"{path}[{index}]");
            }
            else
            {
                frozen.Add(new()
                {
                    EventProperty = mapping.EventProperty,
                    SourceKind = mapping.SourceKind,
                    SourceProperty = mapping.SourceProperty
                });
            }

            index++;
        }

        return frozen.ToImmutable();
    }

    static ConceptRepresentationDefinition FreezeConceptRepresentation(
        ConceptRepresentationDefinition? definition,
        string path,
        AdapterContributionAdmissionContext context)
    {
        if (definition is null)
        {
            context.Missing(path);
            return new ConceptRepresentationDefinition
            {
                Concept = new SubjectId { Value = string.Empty },
                Kind = ConceptRepresentationKind.Unknown
            };
        }

        return new ConceptRepresentationDefinition
        {
            Concept = FreezeSubject(definition.Concept, $"{path}.Concept", context),
            Kind = definition.Kind,
            Primitive = definition.Primitive,
            EnumerationValues = FreezeStrings(definition.EnumerationValues, $"{path}.EnumerationValues", context),
            EnumerationNumbers = definition.EnumerationNumbers is { } numbers ? numbers.ToImmutableArray() : null
        };
    }

    static ConceptAttributeDefinition FreezeConceptAttribute(
        ConceptAttributeDefinition? definition,
        string path,
        AdapterContributionAdmissionContext context)
    {
        if (definition is null)
        {
            context.Missing(path);
            return new ConceptAttributeDefinition
            {
                Concept = new SubjectId { Value = string.Empty },
                Kind = ConceptAttributeKind.Unknown,
                Name = string.Empty
            };
        }

        return new ConceptAttributeDefinition
        {
            Concept = FreezeSubject(definition.Concept, $"{path}.Concept", context),
            Kind = definition.Kind,
            Name = definition.Name ?? string.Empty,
            Reason = definition.Reason
        };
    }

    static ConceptValidationRuleDefinition FreezeConceptValidation(
        ConceptValidationRuleDefinition? definition,
        string path,
        AdapterContributionAdmissionContext context)
    {
        if (definition is null)
        {
            context.Missing(path);
            return new ConceptValidationRuleDefinition
            {
                Concept = new SubjectId { Value = string.Empty },
                RuleIdentity = string.Empty,
                Kind = ConceptValidationRuleKind.Unknown
            };
        }

        return new ConceptValidationRuleDefinition
        {
            Concept = FreezeSubject(definition.Concept, $"{path}.Concept", context),
            RuleIdentity = definition.RuleIdentity ?? string.Empty,
            Kind = definition.Kind,
            Predicate = definition.Predicate,
            Message = definition.Message,
            ImplementationFile = definition.ImplementationFile
        };
    }

    static SpecificationScenarioDefinition FreezeScenario(
        SpecificationScenarioDefinition? definition,
        string path,
        AdapterContributionAdmissionContext context)
    {
        if (definition is null)
        {
            context.Missing(path);
            return new SpecificationScenarioDefinition
            {
                Key = FreezeScenarioKey(null, $"{path}.Key", context),
                Name = string.Empty,
                TargetArtifact = FreezeArtifactKey(null, $"{path}.TargetArtifact", context)
            };
        }

        return new SpecificationScenarioDefinition
        {
            Key = FreezeScenarioKey(definition.Key, $"{path}.Key", context),
            Name = definition.Name ?? string.Empty,
            TargetArtifact = FreezeArtifactKey(definition.TargetArtifact, $"{path}.TargetArtifact", context),
            Steps = FreezeStepKeys(definition.Steps, $"{path}.Steps", context)
        };
    }

    static SpecificationStepDefinition FreezeStep(
        SpecificationStepDefinition? definition,
        string path,
        AdapterContributionAdmissionContext context)
    {
        if (definition is null)
        {
            context.Missing(path);
            return new SpecificationStepDefinition
            {
                Key = FreezeStepKey(null, $"{path}.Key", context),
                Phase = SpecificationStepPhase.Unknown,
                Kind = SpecificationStepKind.Unknown
            };
        }

        return new SpecificationStepDefinition
        {
            Key = FreezeStepKey(definition.Key, $"{path}.Key", context),
            Phase = definition.Phase,
            Kind = definition.Kind,
            Artifact = definition.Artifact is null
                ? null
                : FreezeArtifactKey(definition.Artifact, $"{path}.Artifact", context),
            ErrorCode = definition.ErrorCode,
            ErrorMessage = definition.ErrorMessage,
            Values = FreezeValueKeys(definition.Values, $"{path}.Values", context),
            EventSource = definition.EventSource is null
                ? null
                : FreezeEventSource(definition.EventSource, $"{path}.EventSource", context)
        };
    }

    static SpecificationEventSource FreezeEventSource(
        SpecificationEventSource source,
        string path,
        AdapterContributionAdmissionContext context) => new()
    {
        Kind = source.Kind,
        Type = source.Type is null ? null : FreezeType(source.Type, $"{path}.Type", context),
        Scalar = source.Scalar
    };

    static SpecificationValueDefinition FreezeValue(
        SpecificationValueDefinition? definition,
        string path,
        AdapterContributionAdmissionContext context)
    {
        if (definition is null)
        {
            context.Missing(path);
            return new SpecificationValueDefinition
            {
                Key = FreezeValueKey(null, $"{path}.Key", context),
                Kind = SpecificationValueKind.Unknown
            };
        }

        return new SpecificationValueDefinition
        {
            Key = FreezeValueKey(definition.Key, $"{path}.Key", context),
            Kind = definition.Kind,
            Type = definition.Type is null ? null : FreezeType(definition.Type, $"{path}.Type", context),
            Scalar = definition.Scalar,
            Children = FreezeValueKeys(definition.Children, $"{path}.Children", context)
        };
    }

    static SpecificationScenarioKey FreezeScenarioKey(
        SpecificationScenarioKey? key,
        string path,
        AdapterContributionAdmissionContext context)
    {
        if (key is null)
        {
            context.Missing(path);
            return new SpecificationScenarioKey { Scenario = new SubjectId { Value = string.Empty } };
        }

        return new SpecificationScenarioKey
        {
            Scenario = FreezeSubject(key.Scenario, $"{path}.Scenario", context)
        };
    }

    static SpecificationStepKey FreezeStepKey(
        SpecificationStepKey? key,
        string path,
        AdapterContributionAdmissionContext context)
    {
        if (key is null)
        {
            context.Missing(path);
            return new SpecificationStepKey
            {
                Scenario = FreezeScenarioKey(null, $"{path}.Scenario", context),
                Index = -1
            };
        }

        return new SpecificationStepKey
        {
            Scenario = FreezeScenarioKey(key.Scenario, $"{path}.Scenario", context),
            Index = key.Index
        };
    }

    static SpecificationValueKey FreezeValueKey(
        SpecificationValueKey? key,
        string path,
        AdapterContributionAdmissionContext context)
    {
        if (key is null)
        {
            context.Missing(path);
            return new SpecificationValueKey
            {
                Step = FreezeStepKey(null, $"{path}.Step", context)
            };
        }

        return new SpecificationValueKey
        {
            Step = FreezeStepKey(key.Step, $"{path}.Step", context),
            Path = FreezeStrings(key.Path, $"{path}.Path", context)
        };
    }

    static ImmutableArray<SpecificationStepKey> FreezeStepKeys(
        IReadOnlyList<SpecificationStepKey>? keys,
        string path,
        AdapterContributionAdmissionContext context) =>
        FreezeKeys(keys, path, FreezeStepKey, context);

    static ImmutableArray<SpecificationValueKey> FreezeValueKeys(
        IReadOnlyList<SpecificationValueKey>? keys,
        string path,
        AdapterContributionAdmissionContext context) =>
        FreezeKeys(keys, path, FreezeValueKey, context);

    static ImmutableArray<TKey> FreezeKeys<TKey>(
        IReadOnlyList<TKey>? keys,
        string path,
        Func<TKey?, string, AdapterContributionAdmissionContext, TKey> freezeKey,
        AdapterContributionAdmissionContext context)
        where TKey : class
    {
        if (keys is null)
        {
            context.NullCollection(path);
            return [];
        }

        var frozen = ImmutableArray.CreateBuilder<TKey>();
        for (var index = 0; index < keys.Count; index++)
        {
            frozen.Add(freezeKey(keys[index], $"{path}[{index}]", context));
        }

        return frozen.ToImmutable();
    }

    static ImmutableArray<string> FreezeStrings(
        IReadOnlyList<string>? values,
        string path,
        AdapterContributionAdmissionContext context)
    {
        if (values is null)
        {
            context.NullCollection(path);
            return [];
        }

        return [.. values.Select(value => value ?? string.Empty)];
    }

    static SubjectId FreezeSubject(
        SubjectId? subject,
        string path,
        AdapterContributionAdmissionContext context)
    {
        if (subject is null)
        {
            context.Missing(path);
            return new SubjectId { Value = string.Empty };
        }

        return new SubjectId { Value = subject.Value ?? string.Empty };
    }

    static Evidence FreezeEvidence(
        Evidence? evidence,
        string path,
        AdapterContributionAdmissionContext context)
    {
        if (evidence is null)
        {
            context.Missing(path);
            return new Evidence
            {
                Adapter = new AdapterIdentity { Id = string.Empty, Version = string.Empty },
                Strength = EvidenceStrength.Unknown
            };
        }

        return new Evidence
        {
            Adapter = FreezeIdentity(evidence.Adapter, $"{path}.Adapter", context),
            Strength = evidence.Strength,
            Source = evidence.Source is null ? null : FreezeSource(evidence.Source),
            Explanation = evidence.Explanation
        };
    }

    static ImmutableArray<GenerationDiagnostic> FreezeDiagnostics(
        IReadOnlyList<GenerationDiagnostic>? diagnostics,
        AdapterContributionAdmissionContext context)
    {
        if (diagnostics is null)
        {
            context.NullCollection("Contribution.Diagnostics");
            return [];
        }

        var frozen = ImmutableArray.CreateBuilder<GenerationDiagnostic>();
        for (var index = 0; index < diagnostics.Count; index++)
        {
            var diagnostic = diagnostics[index];
            var path = DiagnosticPath(diagnostic);
            if (diagnostic is null)
            {
                context.Missing(path);
                continue;
            }

            frozen.Add(FreezeDiagnostic(diagnostic, path, context));
        }

        return
        [
            .. frozen
                .OrderBy(diagnostic => diagnostic.Code, StringComparer.Ordinal)
                .ThenBy(diagnostic => (int)diagnostic.Severity)
                .ThenBy(diagnostic => diagnostic.Outcome is null ? int.MinValue : (int)diagnostic.Outcome.Value)
                .ThenBy(diagnostic => diagnostic.Source?.FileIdentity?.Project, StringComparer.Ordinal)
                .ThenBy(diagnostic => diagnostic.Source?.FileIdentity?.Path, StringComparer.Ordinal)
                .ThenBy(diagnostic => diagnostic.Source?.Path, StringComparer.Ordinal)
                .ThenBy(diagnostic => diagnostic.Source?.StartLine)
                .ThenBy(diagnostic => diagnostic.Source?.StartColumn)
                .ThenBy(diagnostic => diagnostic.Source?.EndLine)
                .ThenBy(diagnostic => diagnostic.Source?.EndColumn)
                .ThenBy(diagnostic => diagnostic.Subject?.Value, StringComparer.Ordinal)
                .ThenBy(diagnostic => string.Join('\0', diagnostic.Facts.Select(fact => fact.Value)), StringComparer.Ordinal)
                .ThenBy(diagnostic => diagnostic.Message, StringComparer.Ordinal)
        ];
    }

    static GenerationDiagnostic FreezeDiagnostic(
        GenerationDiagnostic diagnostic,
        string path,
        AdapterContributionAdmissionContext context) => new()
        {
            Code = diagnostic.Code ?? string.Empty,
            Severity = diagnostic.Severity,
            Message = diagnostic.Message ?? string.Empty,
            Outcome = diagnostic.Outcome,
            Facts = FreezeDiagnosticFacts(diagnostic.Facts, $"{path}.Facts", context),
            Source = diagnostic.Source is null ? null : FreezeSource(diagnostic.Source),
            Subject = diagnostic.Subject is null ? null : FreezeSubject(diagnostic.Subject, $"{path}.Subject", context),
            Lineage = diagnostic.Lineage
        };

    static ImmutableArray<FactId> FreezeDiagnosticFacts(
        ImmutableArray<FactId> facts,
        string path,
        AdapterContributionAdmissionContext context)
    {
        if (facts.IsDefault)
        {
            context.NullCollection(path);
            return [];
        }

        var frozen = ImmutableArray.CreateBuilder<FactId>();
        for (var index = 0; index < facts.Length; index++)
        {
            var fact = facts[index];
            if (fact is null)
            {
                context.Missing($"{path}[{index}]");
                continue;
            }

            frozen.Add(new FactId { Value = fact.Value ?? string.Empty });
        }

        return
        [
            .. frozen.OrderBy(fact => fact.Value, StringComparer.Ordinal)
        ];
    }

    static SourceRange FreezeSource(SourceRange source) => new()
    {
        Path = source.Path ?? string.Empty,
        FileIdentity = source.FileIdentity is null
            ? null
            : new SourceFileIdentity
            {
                Project = source.FileIdentity.Project ?? string.Empty,
                Path = source.FileIdentity.Path ?? string.Empty
            },
        StartLine = source.StartLine,
        StartColumn = source.StartColumn,
        EndLine = source.EndLine,
        EndColumn = source.EndColumn
    };

    static string FactPath(GenerationFact? fact)
    {
        var identity = StablePathComponent(fact?.Id?.Value, "invalid-id");
        if (string.IsNullOrEmpty(fact?.Id?.Value))
        {
            var family = fact?.GetType().Name ?? "null";
            var subject = StablePathComponent(fact?.Subject?.Value, "unidentified-subject");
            identity = $"{family}:{subject}";
        }

        return $"Contribution.Facts[{identity}]";
    }

    static string DiagnosticPath(GenerationDiagnostic? diagnostic)
    {
        var code = StablePathComponent(diagnostic?.Code, "unidentified-code");
        return $"Contribution.Diagnostics[{code}]";
    }

    static int FactFamily(GenerationFact fact) => fact switch
    {
        ArtifactFact => (int)GenerationFactCapability.Artifact,
        ArtifactPlacementFact => (int)GenerationFactCapability.ArtifactPlacement,
        ArtifactSourcePlacementCandidateFact => (int)GenerationFactCapability.ArtifactSourcePlacementCandidate,
        RelationshipFact => (int)GenerationFactCapability.Relationship,
        ProductionMappingFact => (int)GenerationFactCapability.ProductionMapping,
        _ => ConceptFamily(fact)
    };

    static int ConceptFamily(GenerationFact fact) => fact switch
    {
        ConceptRepresentationFact => (int)GenerationFactCapability.ConceptRepresentation,
        ConceptAttributeFact => (int)GenerationFactCapability.ConceptAttribute,
        ConceptValidationRuleFact => (int)GenerationFactCapability.ConceptValidationRule,
        ValidatorDeclarationFact => (int)GenerationFactCapability.ValidatorDeclaration,
        ValidatorApplicabilityFact => (int)GenerationFactCapability.ValidatorApplicability,
        ValidationActivationFact => (int)GenerationFactCapability.ValidationActivation,
        _ => SpecificationFamily(fact)
    };

    static int SpecificationFamily(GenerationFact fact) => fact switch
    {
        SpecificationScenarioFact => (int)GenerationFactCapability.SpecificationScenario,
        SpecificationStepFact => (int)GenerationFactCapability.SpecificationStep,
        SpecificationValueFact => (int)GenerationFactCapability.SpecificationValue,
        _ => GranularFamily(fact)
    };

    static int GranularFamily(GenerationFact fact) => fact switch
    {
        ArtifactDeclarationFact => (int)GenerationFactCapability.ArtifactDeclaration,
        ArtifactMemberDeclarationFact => (int)GenerationFactCapability.ArtifactMemberDeclaration,
        ArtifactMemberTypeUseFact => (int)GenerationFactCapability.ArtifactMemberTypeUse,
        TypeUseBindingFact => (int)GenerationFactCapability.TypeUseBinding,
        ArtifactMemberRoleFact => (int)GenerationFactCapability.ArtifactMemberRole,
        _ => TypeUseOmissionFamily(fact)
    };

    static int TypeUseOmissionFamily(GenerationFact fact) => fact switch
    {
        MethodDiagnosticProjectionFact => (int)GenerationFactCapability.MethodDiagnosticProjection,
        OccurrenceOmissionDiagnosticFact => (int)GenerationFactCapability.OccurrenceOmissionDiagnostic,
        TypeUseTargetOmittedFact => (int)GenerationFactCapability.TypeUseTargetOmitted,
        ArtifactMemberRoleSelectionFact => (int)GenerationFactCapability.ArtifactMemberRoleSelection,
        _ => UsageFamily(fact)
    };

    static int UsageFamily(GenerationFact fact) => fact switch
    {
        ArtifactUsageDeclarationFact => (int)GenerationFactCapability.ArtifactUsageDeclaration,
        MethodArtifactUsageFact => (int)GenerationFactCapability.MethodArtifactUsage,
        EntryPointFact => (int)GenerationFactCapability.EntryPoint,
        BackendScopeFact => (int)GenerationFactCapability.BackendScope,
        _ => ObservationFamily(fact)
    };

    static int ObservationFamily(GenerationFact fact) => fact switch
    {
        MethodExecutionClassificationFact => (int)GenerationFactCapability.MethodExecutionClassification,
        MethodFactSupportFact => (int)GenerationFactCapability.MethodFactSupport,
        _ => InputObservationFamily(fact)
    };

    static int InputObservationFamily(GenerationFact fact) => fact switch
    {
        DeclarationInputMemberDeclarationFact => (int)GenerationFactCapability.DeclarationInputMemberDeclaration,
        DeclarationInputMemberTypeUseFact => (int)GenerationFactCapability.DeclarationInputMemberTypeUse,
        EntryPointInputTransferFact => (int)GenerationFactCapability.EntryPointInputTransfer,
        MethodDeclarationExecutionFact => (int)GenerationFactCapability.MethodDeclarationExecution,
        _ => int.MaxValue
    };
}

sealed record FrozenAdapterContributionInput(
    AdapterDescriptor Descriptor,
    AdapterIdentity ContributionAdapter,
    ImmutableArray<GenerationFact> Facts,
    ImmutableArray<GenerationDiagnostic> Diagnostics);
