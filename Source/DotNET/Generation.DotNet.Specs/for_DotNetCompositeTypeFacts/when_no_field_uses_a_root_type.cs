// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;

namespace Cratis.Screenplay.Generation.DotNet.for_DotNetCompositeTypeFacts;

public class when_no_field_uses_a_root_type : given.a_field_type_closure
{
    DotNetCompositeTypeClosure _artifactRoots;
    DotNetCompositeTypeClosure _symbolRoots;

    void Because()
    {
        var project = ProjectWith("""
            using System;
            namespace Shapes;
            public sealed record Travel(Route Route, TimeOnly Time);
            public sealed record Route(int Distance);
            """);
        var roots = new[] { Root(project, "Travel", ArtifactKind.Event) };
        var context = new DotNetAnalysisContext([project]);
        _artifactRoots = DotNetCompositeTypeFacts.EmitForArtifacts(roots, new HashSet<SubjectId>(), context, WithMembers(roots, context));
        _symbolRoots = Emit(project, "Travel");
    }

    [Fact] void should_emit_identical_facts_in_the_same_order() => JsonSerializer.Serialize(_artifactRoots).ShouldEqual(JsonSerializer.Serialize(_symbolRoots));
}
