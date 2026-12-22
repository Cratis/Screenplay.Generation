// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator.when_an_inferred_composite_meets_a_concept.given;

public class a_composite_and_a_concept : for_ScreenplayDefinitionGenerator.given.yielding_concepts
{
    protected static readonly AdapterIdentity Other = new() { Id = "concepts", Version = "1.0.0" };
    protected static readonly ScreenplayGenerationOptions Options = new() { Domain = "Ordering" };

    protected GenerationFact[] Owner(params TypeUseShapeKind[] shape) =>
    [
        .. Command(shape).Select(fact => fact is ArtifactMemberTypeUseFact use
            ? use with { Definition = use.Definition with { Type = use.Definition.Type with { Name = "Permissions" } } }
            : fact)
    ];

    protected ArtifactFact Composite(string name = "Permissions", SubjectId? subject = null) => new()
    {
        Id = new() { Value = $"{Adapter.Id}:composite-{name}" },
        Subject = subject ?? Target,
        Evidence = new() { Adapter = Adapter, Strength = EvidenceStrength.Exact },
        Definition = new() { Key = new() { Subject = subject ?? Target, Kind = ArtifactKind.CompositeType }, Name = name },
        YieldsToConcept = true
    };

    protected static (ArtifactMemberDeclarationFact Declaration, ArtifactMemberTypeUseFact Use) Field(
        ArtifactFact owner, string name, string type, SubjectId? subject = null)
    {
        var member = new ArtifactMemberKey { Artifact = owner.Definition.Key, Name = name };
        return (new ArtifactMemberDeclarationFact
        {
            Id = new() { Value = $"{owner.Id.Value}:{name}-declaration" },
            Subject = owner.Subject,
            Evidence = owner.Evidence,
            Definition = new() { Member = member, DeclarationOrder = 0 }
        }, new ArtifactMemberTypeUseFact
        {
            Id = new() { Value = $"{owner.Id.Value}:{name}-use" },
            Subject = owner.Subject,
            Evidence = owner.Evidence,
            Definition = new() { Member = member, Type = new() { Name = type, ObservedTypeSubject = subject } }
        });
    }

    protected GenerationFact[] ConceptFacts(bool yieldsName = false) => Candidate("enum", yieldsName, primitive: true, producer: Other);

    protected GeneratedScreenplayDefinition Generate(GenerationFact[] application, GenerationFact[] concepts) =>
        Generator.Generate(Snapshot(Completed(Adapter, application), Completed(Other, concepts)), Options);

    protected static IEnumerable<string> CompositeNames(GeneratedScreenplayDefinition result) => result.Graph.Artifacts
        .Where(artifact => artifact.Key.Kind == ArtifactKind.CompositeType)
        .Select(artifact => artifact.Variants.Single().Definition.Name)
        .Order(StringComparer.Ordinal);
}
