// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.for_DotNetCompositeTypeFacts;

public class when_generating_dual_role_field_types : given.a_field_type_closure
{
    GeneratedScreenplayDefinition _result;
    ArtifactKey _travel;

    void Because()
    {
        var project = ProjectWith("""
            namespace Shapes;
            public abstract class Journey
            {
                public Movement[] Movements { get; } = [];
            }
            public sealed class Travel : Journey { }
            public sealed record Movement(int Distance);
            """);
        var context = new DotNetAnalysisContext([project]);
        var travel = Root(project, "Travel", ArtifactKind.Event);
        var movement = Root(project, "Movement", ArtifactKind.Event);
        _travel = travel.Value;
        var roots = new[] { travel, movement };
        var contribution = new AdapterContribution
        {
            Adapter = Adapter,
            Facts = [.. roots.SelectMany(root => EmitEvent(root, project, context, DotNetMemberSurfaceScope.Inherited))]
        };
        var closure = DotNetCompositeTypeFacts.EmitForArtifacts(roots, new HashSet<SubjectId>(), context, contribution);
        _result = new ScreenplayDefinitionGenerator().Generate(
            [contribution with { Facts = [.. contribution.Facts, .. closure.Facts], Diagnostics = closure.Diagnostics }],
            new ScreenplayGenerationOptions { Domain = "Shapes" });
    }

    [Fact] void should_keep_the_movement_event() => _result.Source.ShouldContain("event Movement");
    [Fact] void should_declare_the_movement_value_type() => _result.Source.ShouldContain("type Movement");
    [Fact] void should_print_the_movement_array() => _result.Source.ShouldContain("movements Movement[]");
    [Fact] void should_bind_the_field_to_the_value_type() => _result.Graph.Artifacts.Single(artifact => artifact.Key == _travel)
        .Variants.Single().Definition.Properties.Single().Type.TargetArtifactKind.ShouldEqual(ArtifactKind.CompositeType);
    [Fact] void should_not_report_the_value_type_as_a_capture() => _result.Diagnostics
        .Any(diagnostic => diagnostic.Code == GenerationDiagnosticCodes.ConflictingCompositeTypeName).ShouldBeFalse();

    [Fact] void should_not_report_an_unknown_type() => _result.Diagnostics.Any(diagnostic => diagnostic.Code == "PLAY0165").ShouldBeFalse();
    [Fact] void should_compile() => _result.IsSuccess.ShouldBeTrue();
}
