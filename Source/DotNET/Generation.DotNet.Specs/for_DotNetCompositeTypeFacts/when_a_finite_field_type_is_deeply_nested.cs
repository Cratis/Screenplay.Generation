// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.for_DotNetCompositeTypeFacts;

public class when_a_finite_field_type_is_deeply_nested : given.a_field_type_closure
{
    const int Depth = 80;
    TypeUseDefinition[] _types;

    void Because()
    {
        var levels = string.Join('\n', Enumerable.Range(0, Depth).Select(level =>
            $"public sealed class Level{level} : System.Collections.Generic.List<Level{level + 1}>;"));
        var arrays = string.Concat(Enumerable.Repeat("[]", Depth));
        var lists = string.Concat(Enumerable.Repeat("System.Collections.Generic.List<", Depth)) + "int" + new string('>', Depth);
        var project = ProjectWith($$"""
            namespace Shapes;
            public sealed record Travel(int{{arrays}} Arrays, {{lists}} Lists, Level0 Declared);
            {{levels}}
            public sealed class Level{{Depth}};
            """);
        var context = new DotNetAnalysisContext([project]);
        _types = [.. EmitEvent(Root(project, "Travel", ArtifactKind.Event), project, context)
            .OfType<ArtifactMemberTypeUseFact>()
            .Select(use => use.Definition.Type)];
    }

    [Fact] void should_keep_every_layer() => _types.Select(type => type.Shape.Count).ShouldEqual(Depth + 1, Depth + 1, Depth + 1);
    [Fact] void should_reach_the_real_terminals() => _types.Select(type => type.Name).ShouldEqual("Int", "Int", $"Level{Depth}");
}
