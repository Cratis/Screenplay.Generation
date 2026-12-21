// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;

namespace Cratis.Screenplay.Generation.DotNet.for_DotNetCompositeTypeFacts;

public class when_roots_form_a_nested_field_type_chain : given.a_field_type_closure
{
    DotNetCompositeTypeClosure _forward;
    DotNetCompositeTypeClosure _reverse;

    void Because()
    {
        var project = ProjectWith("""
            namespace Shapes;
            public sealed record Travel(Leg Outbound, Leg Return);
            public sealed record Leg(Movement Movement);
            public sealed record Movement(Position Start);
            public sealed record Position(int Distance);
            """);
        var context = new DotNetAnalysisContext([project]);
        var roots = new[]
        {
            Root(project, "Travel", ArtifactKind.Command),
            Root(project, "Leg", ArtifactKind.Event),
            Root(project, "Movement", ArtifactKind.Event)
        };
        var declared = new HashSet<SubjectId>();
        var contribution = WithMembers(roots, context);
        _forward = DotNetCompositeTypeFacts.EmitForArtifacts(roots, declared, context, contribution);
        _reverse = DotNetCompositeTypeFacts.EmitForArtifacts([.. roots.Reverse()], declared, context, contribution with { Facts = [.. contribution.Facts.Reverse()] });
    }

    [Fact] void should_nominate_each_reachable_type_once_in_canonical_order() => _forward.Facts.OfType<ArtifactFact>()
        .Select(fact => fact.Definition.Name).ShouldEqual(["Leg", "Movement", "Position"]);

    [Theory]
    [InlineData(ArtifactKind.Event)]
    [InlineData(ArtifactKind.CompositeType)]
    void should_bind_movement_for_each_role_of_leg(ArtifactKind kind) => _forward.Facts.OfType<TypeUseBindingFact>()
        .Single(fact => fact.Definition.Member.Name == "movement" && fact.Definition.Member.Artifact.Kind == kind)
        .Definition.Target.ShouldEqual(_forward.Facts.OfType<ArtifactFact>().Single(fact => fact.Definition.Name == "Movement").Definition.Key);

    [Fact] void should_not_duplicate_bindings_or_bind_single_role_values() => _forward.Facts.OfType<TypeUseBindingFact>().Count().ShouldEqual(4);

    [Fact] void should_emit_identical_facts_and_diagnostics_for_permuted_roots() => JsonSerializer.Serialize(_reverse).ShouldEqual(JsonSerializer.Serialize(_forward));
}
