// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;

namespace Cratis.Screenplay.Generation;

/// <summary>Withdraws inferred composite roles and their exclusively reachable nested composites before binding.</summary>
static class CompositeConceptYieldSelection
{
    static readonly GenerationDerivationRuleIdentity _rule = new() { Id = "cratis.screenplay.composite-concept-yield", Version = "1.0.0" };

    public static EffectiveGenerationInputs Select(EffectiveGenerationInputs input)
    {
        var nominations = input.Facts.OfType<ArtifactFact>()
            .Where(fact => fact is { YieldsToConcept: true, Definition.Key: { Kind: ArtifactKind.CompositeType, Scope: null } })
            .ToLookup(fact => fact.Definition.Key, fact => fact.Evidence.Adapter);
        if (nominations.Count == 0)
        {
            return input;
        }

        var concepts = input.Facts.Where(IsUnscopedConceptDeclaration)
            .ToLookup(fact => CompositeKey(fact.Subject));
        var roots = nominations.Select(group => group.Key).Where(concepts.Contains).ToHashSet();
        if (roots.Count == 0)
        {
            return input;
        }

        var yieldable = YieldableKeys(input.Facts, nominations);
        roots.IntersectWith(yieldable);
        if (roots.Count == 0)
        {
            return input;
        }

        var withdrawn = WithdrawnFacts(input.Facts, SelectKeys(input.Facts, roots, yieldable), nominations);
        return RecordYield(input, withdrawn, roots.SelectMany(root => concepts[root]));
    }

    static bool IsUnscopedConceptDeclaration(GenerationFact fact) =>
        DeclaredKey(fact) is { Kind: ArtifactKind.Concept, Scope: null } key && key.Subject == fact.Subject;

    static HashSet<ArtifactKey> YieldableKeys(
        ImmutableArray<GenerationFact> facts,
        ILookup<ArtifactKey, AdapterIdentity> nominations)
    {
        var keys = nominations.Select(group => group.Key).ToHashSet();
        foreach (var fact in facts)
        {
            if (OwnerOf(fact) is { } owner && BlocksYield(fact, nominations[owner]))
            {
                keys.Remove(owner);
            }

            if (fact is TypeUseBindingFact binding && !nominations[binding.Definition.Target].Contains(fact.Evidence.Adapter))
            {
                keys.Remove(binding.Definition.Target);
            }

            if (fact is ArtifactFact artifact)
            {
                keys.ExceptWith(artifact.Definition.Properties.Select(property => property.Type)
                    .Where(type => type is { Subject: not null, TargetArtifactKind: ArtifactKind.CompositeType })
                    .Select(type => CompositeKey(type.Subject!, type.Scope)));
            }
        }

        return keys;
    }

    static bool BlocksYield(GenerationFact fact, IEnumerable<AdapterIdentity> producers) =>
        fact is ArtifactDeclarationFact or ArtifactFact { YieldsToConcept: false } || !producers.Contains(fact.Evidence.Adapter);

    static HashSet<ArtifactKey> SelectKeys(
        ImmutableArray<GenerationFact> facts,
        HashSet<ArtifactKey> roots,
        HashSet<ArtifactKey> yieldable)
    {
        var references = References(facts).Where(reference => yieldable.Contains(reference.Target) && !roots.Contains(reference.Target)).ToArray();
        var byOwner = references.ToLookup(reference => reference.Owner, reference => reference.Target);
        var candidates = Reach(roots.SelectMany(root => byOwner[root]), byOwner);

        // Only prune candidates made unreachable by this yield. Traverse again from surviving owners
        // so references inside an otherwise unreachable cycle cannot keep that cycle alive.
        // An artifact's reference to its own subject does not keep the composite role of that subject.
        var surviving = references
            .Where(reference => reference.Owner is null ||
                (reference.Owner.Subject != reference.Target.Subject && !roots.Contains(reference.Owner) && !candidates.Contains(reference.Owner)))
            .Select(reference => reference.Target);
        var retained = Reach(surviving, byOwner);
        candidates.ExceptWith(retained);
        candidates.UnionWith(roots);
        return candidates;
    }

    static HashSet<ArtifactKey> Reach(IEnumerable<ArtifactKey> start, ILookup<ArtifactKey?, ArtifactKey> byOwner)
    {
        var reached = new HashSet<ArtifactKey>();
        var pending = new Queue<ArtifactKey>(start);
        while (pending.TryDequeue(out var key))
        {
            if (reached.Add(key))
            {
                foreach (var target in byOwner[key])
                {
                    pending.Enqueue(target);
                }
            }
        }

        return reached;
    }

    static IEnumerable<Reference> References(ImmutableArray<GenerationFact> facts)
    {
        var members = facts.OfType<ArtifactMemberTypeUseFact>().ToLookup(GenerationFactInstance.Of, fact => fact.Definition.Member.Artifact);
        return facts.SelectMany<GenerationFact, Reference>(fact => fact switch
        {
            ArtifactFact artifact => artifact.Definition.Properties.Select(property => property.Type)
                .Where(type => type is { Subject: not null, TargetArtifactKind: null or ArtifactKind.CompositeType })
                .Select(type => new Reference(artifact.Definition.Key, CompositeKey(type.Subject!, type.Scope))),
            ArtifactMemberTypeUseFact member when member.Definition.Type.ObservedTypeSubject is { } observed =>
                [new(member.Definition.Member.Artifact, CompositeKey(observed, member.Definition.Type.ObservedScope))],
            DeclarationInputMemberTypeUseFact member when member.Definition.Type.ObservedTypeSubject is { } observed =>
                [new(null, CompositeKey(observed, member.Definition.Type.ObservedScope))],
            TypeUseCompatibilityProjectionFact projection when projection.Definition.Type.ObservedTypeSubject is { } observed =>
                members[LocalUse(projection, projection.Definition.TypeUse)].DefaultIfEmpty()
                    .Select(owner => new Reference(owner, CompositeKey(observed, projection.Definition.Type.ObservedScope))),
            TypeUseBindingFact binding => [new(binding.Definition.Member.Artifact, binding.Definition.Target)],
            _ => []
        });
    }

    static HashSet<GenerationFactInstance> WithdrawnFacts(
        ImmutableArray<GenerationFact> facts,
        HashSet<ArtifactKey> keys,
        ILookup<ArtifactKey, AdapterIdentity> nominations)
    {
        GenerationFact[] owned = [.. facts.Where(fact => OwnerOf(fact) is { } owner && keys.Contains(owner) && nominations[owner].Contains(fact.Evidence.Adapter))];
        var uses = owned.OfType<ArtifactMemberTypeUseFact>().Select(GenerationFactInstance.Of).ToHashSet();
        var withdrawn = owned.Concat(facts.Where(fact => fact switch
        {
            TypeUseBindingFact binding => keys.Contains(binding.Definition.Target) && nominations[binding.Definition.Target].Contains(fact.Evidence.Adapter),
            TypeUseBindingPolicyFact policy => uses.Contains(LocalUse(policy, policy.Definition.TypeUse)),
            TypeUseCompatibilityProjectionFact projection => uses.Contains(LocalUse(projection, projection.Definition.TypeUse)),
            _ => false
        }));
        return [.. withdrawn.Select(GenerationFactInstance.Of)];
    }

    static EffectiveGenerationInputs RecordYield(
        EffectiveGenerationInputs input,
        HashSet<GenerationFactInstance> withdrawn,
        IEnumerable<GenerationFact> concepts)
    {
        var dispositions = input.Dispositions.ToBuilder();
        foreach (var instance in withdrawn)
        {
            dispositions[instance] = GenerationFactDisposition.ProvenanceOnly;
        }

        return input with
        {
            Facts = [.. input.Facts.Where(fact => !withdrawn.Contains(GenerationFactInstance.Of(fact)))],
            Dispositions = dispositions.ToImmutable(),
            CompositeYieldRules =
            [
                new()
                {
                    Rule = _rule,
                    Inputs = [.. input.Facts.Where(fact => withdrawn.Contains(GenerationFactInstance.Of(fact)))
                        .Concat(concepts).Select(fact => fact.Id).Distinct().OrderBy(id => id.Value, StringComparer.Ordinal)]
                }
            ]
        };
    }

    static ArtifactKey? DeclaredKey(GenerationFact fact) => fact switch
    {
        ArtifactFact artifact => artifact.Definition.Key,
        ArtifactDeclarationFact declaration => declaration.Definition.Artifact,
        _ => null
    };

    static ArtifactKey? OwnerOf(GenerationFact fact) => fact is ArtifactMemberRoleSelectionFact selection
        ? selection.Definition.Artifact
        : DeclaredKey(fact) ?? MemberOwner(fact);

    static ArtifactKey? MemberOwner(GenerationFact fact) => fact switch
    {
        ArtifactMemberDeclarationFact member => member.Definition.Member.Artifact,
        ArtifactMemberTypeUseFact member => member.Definition.Member.Artifact,
        TypeUseBindingFact binding => binding.Definition.Member.Artifact,
        TypeUseTargetOmittedFact omission => omission.Definition.Member.Artifact,
        ArtifactMemberRoleFact role => role.Definition.Member.Artifact,
        _ => null
    };

    static GenerationFactInstance LocalUse(GenerationFact fact, FactId use) => new(fact.Evidence.Adapter, use, fact.Subject);

    static ArtifactKey CompositeKey(SubjectId subject, BackendScopeKey? scope = null) => new() { Subject = subject, Kind = ArtifactKind.CompositeType, Scope = scope };

    sealed record Reference(ArtifactKey? Owner, ArtifactKey Target);
}
