// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.for_DotNetCompositeTypeFacts;

public class when_field_types_form_a_cycle : given.a_field_type_closure
{
    DotNetCompositeTypeClosure _result;

    void Because() => _result = Emit(
        ProjectWith("""
            using System.Collections.Generic;
            namespace Shapes;
            public sealed record NodeChanged(Node Node);
            public sealed record Node(Node? Parent, IReadOnlyList<Node> Children);
            """),
        "NodeChanged");

    [Fact] void should_terminate_with_one_node_fact() => _result.Facts.OfType<ArtifactFact>().Select(_ => _.Definition.Name).ShouldEqual(["Node"]);
}
