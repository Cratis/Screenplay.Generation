// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;

namespace Cratis.Screenplay.Generation.DotNet;

sealed class DotNetArtifactFieldUses
{
    readonly AdapterIdentity _adapter;
    readonly Dictionary<ArtifactKey, SubjectId> _sourceSubjects;
    readonly ILookup<ArtifactMemberKey, ArtifactKey> _bindings;
    readonly HashSet<SubjectId> _blocked;

    public DotNetArtifactFieldUses(
        IReadOnlyList<KeyValuePair<INamedTypeSymbol, ArtifactKey>> roots,
        DotNetAnalysisContext context,
        AdapterContribution contribution)
    {
        _adapter = contribution.Adapter;
        _sourceSubjects = roots.ToLookup(root => root.Value, root => context.SubjectForType(root.Key))
            .Where(group => group.First() is not null && group.All(subject => subject == group.First()))
            .ToDictionary(group => group.Key, group => group.First()!);
        _bindings = contribution.Facts.OfType<TypeUseBindingFact>()
            .ToLookup(fact => fact.Definition.Member, fact => fact.Definition.Target);
        InitialUses = [.. UsesOf(contribution.Facts)];
        _blocked = BlockedSubjects(contribution.Facts);
    }

    public IReadOnlyList<MemberUse> InitialUses { get; }

    public static IEnumerable<MemberUse> UsesOf(IEnumerable<GenerationFact> facts) => facts.SelectMany(UsesOf);

    public bool IsBlocked(SubjectId subject) => _blocked.Contains(subject);

    public SubjectId SourceSubject(ArtifactKey key) => _sourceSubjects.GetValueOrDefault(key, key.Subject);

    public IEnumerable<TypeUseBindingFact> BindingsFor(IEnumerable<MemberUse> uses, HashSet<SubjectId> emitted) => uses
        .Where(use => emitted.Contains(use.Subject) && !_bindings[use.Member].Contains(use.Target))
        .OrderBy(use => use.Fact.Id.Value, StringComparer.Ordinal)
        .DistinctBy(use => (use.Member, use.Subject))
        .Select(use => new TypeUseBindingFact
        {
            Id = DotNetTypeUseFacts.FactIdFor(_adapter.Id, "type-use-binding", use.Member, use.Member.Name),
            Subject = use.Member.Artifact.Subject,
            Evidence = use.Fact.Evidence,
            Definition = new() { Member = use.Member, Target = use.Target }
        });

    static IEnumerable<MemberUse> UsesOf(GenerationFact fact) => fact switch
    {
        // A jagged-array view has no target, so it is not a use to bind.
        ArtifactMemberTypeUseFact { Definition: { UseLegacyJaggedArrayReference: false, Type.ObservedTypeSubject: { } subject } } use =>
            [new(use.Definition.Member, subject, use) { Scope = use.Definition.Type.ObservedScope }],
        ArtifactFact artifact => LegacyUsesOf(artifact),
        _ => []
    };

    static IEnumerable<MemberUse> LegacyUsesOf(ArtifactFact artifact) => artifact.Definition.Properties
        .Where(property => property.Type.Subject is not null)
        .Select(property => new MemberUse(new() { Artifact = artifact.Definition.Key, Name = property.Name }, property.Type.Subject!, artifact)
        {
            Scope = property.Type.Scope,
            Kind = property.Type.TargetArtifactKind
        });

    static bool HasMultipleTargets(IGrouping<ArtifactMemberKey, MemberUse> uses) => uses
        .Select(use => (use.Subject, use.Scope)).Distinct().Skip(1).Any();

    HashSet<SubjectId> BlockedSubjects(IReadOnlyList<GenerationFact> facts)
    {
        var policies = facts.OfType<TypeUseBindingPolicyFact>().Select(fact => fact.Definition.TypeUse);
        var projections = facts.OfType<TypeUseCompatibilityProjectionFact>().ToArray();
        var transformedUses = policies.Concat(projections.Select(fact => fact.Definition.TypeUse)).ToHashSet();
        return
        [
            .. InitialUses.Where(use => !CanBind(use, transformedUses)).Select(use => use.Subject),
            .. InitialUses.GroupBy(use => use.Member).Where(HasMultipleTargets).SelectMany(uses => uses.Select(use => use.Subject)),
            .. facts.OfType<DeclarationInputMemberTypeUseFact>().Select(use => use.Definition.Type.ObservedTypeSubject).OfType<SubjectId>(),
            .. projections.Select(projection => projection.Definition.Type.ObservedTypeSubject).OfType<SubjectId>()
        ];
    }

    bool CanBind(MemberUse use, HashSet<FactId> transformedUses) =>
        _sourceSubjects.ContainsKey(use.Member.Artifact) && use.Fact.Evidence.Adapter == _adapter &&
        use.Scope is null && use.Kind is null or ArtifactKind.CompositeType &&
        !transformedUses.Contains(use.Fact.Id) && _bindings[use.Member].All(target => target == use.Target);

    internal sealed record MemberUse(ArtifactMemberKey Member, SubjectId Subject, GenerationFact Fact)
    {
        public BackendScopeKey? Scope { get; init; }
        public ArtifactKind? Kind { get; init; }
        public ArtifactKey Target => new() { Subject = Subject, Kind = ArtifactKind.CompositeType };
    }
}
