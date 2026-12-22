// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator.when_an_inferred_composite_meets_a_concept;

public class and_nested_composites_are_only_reachable_through_it : given.a_composite_and_a_concept
{
    GeneratedScreenplayDefinition _result = null!;

    void Because()
    {
        var contact = Composite();
        var nested = Nested("Nested");
        var cycleStart = Nested("CycleStart");
        var cycleEnd = Nested("CycleEnd");
        var shared = Nested("Shared");
        var sharedLeaf = Nested("SharedLeaf");
        var unrelated = Nested("Unrelated");
        var (rootDeclaration, rootUse) = Field(contact, "nested", "Nested", nested.Subject);
        var (nestedDeclaration, nestedUse) = Field(nested, "cycle", "CycleStart", cycleStart.Subject);
        var (startDeclaration, startUse) = Field(cycleStart, "end", "CycleEnd", cycleEnd.Subject);
        var (endDeclaration, endUse) = Field(cycleEnd, "start", "CycleStart", cycleStart.Subject);
        var (sharedDeclaration, sharedUse) = Field(shared, "leaf", "SharedLeaf", sharedLeaf.Subject);
        var (leafDeclaration, leafUse) = Field(sharedLeaf, "value", "Int");
        var (unrelatedDeclaration, unrelatedUse) = Field(unrelated, "value", "Int");
        contact = WithReference(WithReference(contact, shared), sharedLeaf);
        GenerationFact[] application =
        [
            .. Owner(), .. Event("SharedRecorded", "Recording", Property("shared", "Shared", shared.Subject)),
            contact, rootDeclaration, rootUse, nested, nestedDeclaration, nestedUse, cycleStart, startDeclaration, startUse,
            cycleEnd, endDeclaration, endUse, shared, sharedDeclaration, sharedUse, sharedLeaf, leafDeclaration, leafUse,
            unrelated, unrelatedDeclaration, unrelatedUse
        ];
        _result = Generate(application, ConceptFacts());
    }

    [Fact] void should_only_keep_nested_types_reachable_from_retained_owners_and_preexisting_orphans() =>
        CompositeNames(_result).ShouldEqual("Shared", "SharedLeaf", "Unrelated");

    ArtifactFact Nested(string name) => Composite(name, new() { Value = $"dotnet://Ordering/{name}" });

    static ArtifactFact WithReference(ArtifactFact owner, ArtifactFact target) => owner with
    {
        Definition = owner.Definition with
        {
            Properties = [.. owner.Definition.Properties, Property(target.Definition.Name, target.Definition.Name, target.Subject)]
        }
    };
}
