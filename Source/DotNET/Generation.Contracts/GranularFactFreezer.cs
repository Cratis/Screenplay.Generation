// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;

namespace Cratis.Screenplay.Generation;

static class GranularFactFreezer
{
    public static GenerationFact? Freeze(
        GenerationFact fact,
        FactEnvelope envelope,
        AdapterContributionAdmissionContext context)
    {
        var definitionPath = $"{envelope.Path}.Definition";
        return fact switch
        {
            ArtifactDeclarationFact declaration => new ArtifactDeclarationFact
            {
                Id = envelope.Id,
                Subject = envelope.Subject,
                Evidence = envelope.Evidence,
                Definition = FreezeArtifactDeclaration(declaration.Definition, definitionPath, context)
            },
            ArtifactMemberDeclarationFact member => new ArtifactMemberDeclarationFact
            {
                Id = envelope.Id,
                Subject = envelope.Subject,
                Evidence = envelope.Evidence,
                Definition = FreezeMemberDeclaration(member.Definition, definitionPath, context)
            },
            ArtifactMemberTypeUseFact typeUse => new ArtifactMemberTypeUseFact
            {
                Id = envelope.Id,
                Subject = envelope.Subject,
                Evidence = envelope.Evidence,
                Definition = FreezeMemberTypeUse(typeUse.Definition, definitionPath, context)
            },
            TypeUseBindingFact binding => new TypeUseBindingFact
            {
                Id = envelope.Id,
                Subject = envelope.Subject,
                Evidence = envelope.Evidence,
                Definition = FreezeBinding(binding.Definition, definitionPath, context)
            },
            ArtifactMemberRoleFact role => new ArtifactMemberRoleFact
            {
                Id = envelope.Id,
                Subject = envelope.Subject,
                Evidence = envelope.Evidence,
                Definition = FreezeMemberRole(role.Definition, definitionPath, context)
            },
            _ => null
        };
    }

    public static TypeUseTargetOmittedFact Freeze(
        TypeUseTargetOmittedFact fact,
        FactEnvelope envelope,
        AdapterContributionAdmissionContext context)
    {
        if (fact.Definition?.Diagnostic is null)
        {
            context.Missing($"{envelope.Path}.Definition.Diagnostic");
        }

        return new TypeUseTargetOmittedFact
        {
            Id = envelope.Id,
            Subject = envelope.Subject,
            Evidence = envelope.Evidence,
            Definition = new TypeUseTargetOmittedDefinition
            {
                Member = FreezeMemberKey(fact.Definition?.Member, $"{envelope.Path}.Definition.Member", context),
                Diagnostic = AdapterContributionFreezer.FreezeMethodDiagnostic(
                    fact.Definition?.Diagnostic ?? new GenerationDiagnostic { Code = string.Empty, Severity = GenerationDiagnosticSeverity.Unknown, Message = string.Empty },
                    $"{envelope.Path}.Definition.Diagnostic",
                    context)
            }
        };
    }

    internal static ArtifactKey FreezeArtifactKey(
        ArtifactKey? key,
        string path,
        AdapterContributionAdmissionContext context)
    {
        if (key is null)
        {
            context.Missing(path);
            return new ArtifactKey
            {
                Subject = new SubjectId { Value = string.Empty },
                Kind = ArtifactKind.Unknown
            };
        }

        return new ArtifactKey
        {
            Subject = FreezeSubject(key.Subject, $"{path}.Subject", context),
            Kind = key.Kind,
            Scope = BackendScopeFreezer.Key(key.Scope, $"{path}.Scope", context)
        };
    }

    internal static SubjectId FreezeSubject(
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

    internal static TypeUseDefinition FreezeTypeUse(
        TypeUseDefinition? type,
        string path,
        AdapterContributionAdmissionContext context)
    {
        if (type is null)
        {
            context.Missing(path);
            return new TypeUseDefinition { Name = string.Empty, Shape = [] };
        }

        return new TypeUseDefinition
        {
            Name = type.Name ?? string.Empty,
            ObservedTypeSubject = type.ObservedTypeSubject is null
                ? null
                : FreezeSubject(type.ObservedTypeSubject, $"{path}.ObservedTypeSubject", context),
            Shape = FreezeShape(type.Shape, $"{path}.Shape", context),
            ObservedScope = BackendScopeFreezer.Key(type.ObservedScope, $"{path}.ObservedScope", context),
            Nodes = TypeUseCompatibilityProjectionAdmission.FreezeNodes(type.Nodes, $"{path}.Nodes", context)
        };
    }

    static ArtifactDeclarationDefinition FreezeArtifactDeclaration(
        ArtifactDeclarationDefinition? definition,
        string path,
        AdapterContributionAdmissionContext context)
    {
        if (definition is null)
        {
            context.Missing(path);
            return new ArtifactDeclarationDefinition
            {
                Artifact = FreezeArtifactKey(null, $"{path}.Artifact", context),
                Name = string.Empty
            };
        }

        return new ArtifactDeclarationDefinition
        {
            Artifact = FreezeArtifactKey(definition.Artifact, $"{path}.Artifact", context),
            Name = definition.Name ?? string.Empty,
            Description = definition.Description,
            File = definition.File,
            NameConflictYield = ConceptNameYieldAdmission.Freeze(definition.NameConflictYield, $"{path}.NameConflictYield", context)
        };
    }

    static ArtifactMemberDeclarationDefinition FreezeMemberDeclaration(
        ArtifactMemberDeclarationDefinition? definition,
        string path,
        AdapterContributionAdmissionContext context) =>
        FreezeDefinition(definition, path, context, d => d.Member, (frozen, member) => new()
        {
            Member = member,
            DeclarationOrder = frozen?.DeclarationOrder ?? -1
        });

    static ArtifactMemberTypeUseDefinition FreezeMemberTypeUse(
        ArtifactMemberTypeUseDefinition? definition,
        string path,
        AdapterContributionAdmissionContext context) =>
        FreezeDefinition(definition, path, context, d => d.Member, (frozen, member) => new()
        {
            Member = member,
            Type = FreezeTypeUse(frozen?.Type, $"{path}.Type", context),
            UseLegacyJaggedArrayReference = frozen?.UseLegacyJaggedArrayReference ?? false,
            CollectionOrigins = frozen?.CollectionOrigins is { } origins ? [.. origins] : null
        });

    static TypeUseBindingDefinition FreezeBinding(
        TypeUseBindingDefinition? definition,
        string path,
        AdapterContributionAdmissionContext context) =>
        FreezeDefinition(definition, path, context, d => d.Member, (frozen, member) => new()
        {
            Member = member,
            Target = FreezeArtifactKey(frozen?.Target, $"{path}.Target", context)
        });

    static ArtifactMemberRoleDefinition FreezeMemberRole(
        ArtifactMemberRoleDefinition? definition,
        string path,
        AdapterContributionAdmissionContext context) =>
        FreezeDefinition(definition, path, context, d => d.Member, (frozen, member) => new()
        {
            Member = member,
            Role = frozen?.Role ?? ArtifactMemberRoleKind.Unknown
        });

    static TDefinition FreezeDefinition<TDefinition>(
        TDefinition? definition,
        string path,
        AdapterContributionAdmissionContext context,
        Func<TDefinition, ArtifactMemberKey?> memberOf,
        Func<TDefinition?, ArtifactMemberKey, TDefinition> freeze)
        where TDefinition : class
    {
        if (definition is null)
        {
            context.Missing(path);
        }

        return freeze(definition, FreezeMemberKey(definition is null ? null : memberOf(definition), $"{path}.Member", context));
    }

    static ArtifactMemberKey FreezeMemberKey(
        ArtifactMemberKey? member,
        string path,
        AdapterContributionAdmissionContext context)
    {
        if (member is null)
        {
            context.Missing(path);
            return new ArtifactMemberKey
            {
                Artifact = FreezeArtifactKey(null, $"{path}.Artifact", context),
                Name = string.Empty
            };
        }

        return new ArtifactMemberKey
        {
            Artifact = FreezeArtifactKey(member.Artifact, $"{path}.Artifact", context),
            Name = member.Name ?? string.Empty
        };
    }

    static ImmutableArray<TypeUseShapeKind> FreezeShape(
        IReadOnlyList<TypeUseShapeKind>? shape,
        string path,
        AdapterContributionAdmissionContext context)
    {
        if (shape is null)
        {
            context.NullCollection(path);
            return [];
        }

        return [.. shape];
    }
}
