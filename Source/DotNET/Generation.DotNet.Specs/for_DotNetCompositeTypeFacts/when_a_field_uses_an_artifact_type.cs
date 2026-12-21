// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.for_DotNetCompositeTypeFacts;

public class when_a_field_uses_an_artifact_type : given.a_field_type_closure
{
    DotNetCompositeTypeClosure _result;
    ArtifactKey _owner;
    ArtifactKey _target;

    void Because()
    {
        var project = ProjectWith("""
            using System.Collections.Generic;
            namespace Shapes;
            public sealed record Travel(List<Movement> Movements);
            public sealed record Movement(int Distance);
            """);
        var travel = Root(project, "Travel", ArtifactKind.ReadModel);
        var scope = new BackendScopeKey { Store = new SubjectId { Value = "store:travel" } };
        _owner = travel.Value with { Subject = new() { Value = "read-model:travel" }, Scope = scope };
        var movement = Root(project, "Movement", ArtifactKind.Event);
        _target = movement.Value with { Kind = ArtifactKind.CompositeType };
        var roots = new[] { new KeyValuePair<INamedTypeSymbol, ArtifactKey>(travel.Key, _owner), movement };
        var context = new DotNetAnalysisContext([project]);
        _result = DotNetCompositeTypeFacts.EmitForArtifacts(roots, new HashSet<SubjectId>(), context, WithMembers(roots, context));
    }

    [Fact] void should_nominate_the_composite_under_the_artifact_name() => _result.Facts.OfType<ArtifactFact>()
        .Select(fact => (fact.Definition.Key, fact.Definition.Name)).Single().ShouldEqual((_target, "Movement"));

    [Fact] void should_bind_the_exact_artifact_member_to_the_composite() => _result.Facts.OfType<TypeUseBindingFact>()
        .Select(fact => (fact.Definition.Member.Artifact, fact.Definition.Member.Name, fact.Definition.Target)).Single()
        .ShouldEqual((_owner, "movements", _target));

    [Fact] void should_not_report_artifact_as_field_type() => _result.Diagnostics.ShouldBeEmpty();
}
