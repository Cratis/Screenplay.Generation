// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator.when_mapping_produced_event_properties;

public class with_a_backend_scope : given.a_production_to_map
{
    static readonly BackendScopeKey _scope = new() { Store = SubjectOf("Stores.Registration"), EventModelName = "Shared" };

    GeneratedScreenplayDefinition _result;

    void Because()
    {
        var mapping = Mappings(Map("name", "name"));
        _result = Generate(
        [
            new BackendScopeFact
            {
                Id = new() { Value = "backend-scope" },
                Subject = _scope.Store,
                Evidence = EvidenceAt("Stores/Registration.cs", 5),
                Definition = new() { Key = _scope, Name = "Shared store" }
            },
            .. Registration().Select(Scoped),
            mapping with { Definition = mapping.Definition with { Production = Scoped(mapping.Definition.Production) } }
        ]);
    }

    [Fact] void should_keep_the_proven_mapping() => _result.Source.ShouldContain("name = name");
    [Fact] void should_partially_lower_the_mapping_fact() => MappingRecord(_result).Disposition.ShouldEqual(GenerationFactDisposition.PartiallyLowered);
    [Fact] void should_keep_both_diagnostics_on_the_fact() => MappingRecord(_result).Diagnostics.Select(_ => _.Code).ShouldContainOnly("GEN0109", GenerationDiagnosticCodes.BackendScopeNotSupported);

    static RelationshipKey Scoped(RelationshipKey key) => key with { SourceScope = _scope, TargetScope = _scope };

    static GenerationFact Scoped(GenerationFact fact) => fact switch
    {
        ArtifactFact artifact => artifact with { Definition = artifact.Definition with { Key = artifact.Definition.Key with { Scope = _scope } } },
        ArtifactPlacementFact placement => placement with { Artifact = placement.Artifact with { Scope = _scope } },
        RelationshipFact relationship => relationship with { Definition = relationship.Definition with { Key = Scoped(relationship.Definition.Key) } },
        _ => fact
    };
}
