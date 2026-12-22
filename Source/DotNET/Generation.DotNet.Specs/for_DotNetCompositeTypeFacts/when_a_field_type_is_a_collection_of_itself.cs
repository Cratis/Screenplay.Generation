// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Screenplay.Generation.DotNet.given;

namespace Cratis.Screenplay.Generation.DotNet.for_DotNetCompositeTypeFacts;

public class when_a_field_type_is_a_collection_of_itself : given.a_field_type_closure
{
    static readonly string[] _members = ["node", "nodes", "matrix", "optional", "listed", "mutual", "expanding"];
    ArtifactMemberTypeUseFact[] _uses = [];
    PropertyDefinition[] _legacy = [];
    TypeUseDefinition[] _projected = [];
    DotNetCompositeTypeClosure _closure = null!;
    GeneratedScreenplayDefinition _result = null!;
    bool _ended;

    void Because()
    {
        var project = ProjectWith("""
            using System.Collections.Generic;
            namespace Shapes;
            public sealed record Travel(Node Node, Node[] Nodes, Node[][] Matrix, Optional Optional, List<Node> Listed, First Mutual, Growing<int> Expanding);
            public sealed class Node : List<Node> { public string Label => ""; }
            public sealed class Optional : List<Optional?> { public string Label => ""; }
            public sealed class First : List<Second> { public string Label => ""; }
            public sealed class Second : List<First> { public string Label => ""; }
            public sealed class Growing<T> : List<Growing<List<T>>>;
            """);
        var context = new DotNetAnalysisContext([project]);
        var root = Root(project, "Travel", ArtifactKind.Event);
        var types = DotNetTypeShapes.PropertiesOf(root.Key, context);
        var symbols = root.Key.GetMembers().OfType<IPropertySymbol>()
            .Where(property => property.DeclaredAccessibility == Accessibility.Public)
            .Select(property => property.Type)
            .ToArray();

        _ended = a_time_limit.Ends(() =>
        {
            var contribution = new AdapterContribution { Adapter = Adapter, Facts = EmitEvent(root, project, context) };
            _uses = [.. contribution.Facts.OfType<ArtifactMemberTypeUseFact>()];
            _legacy = [.. types];
            _projected = [.. symbols.Select(type => DotNetTypeUseCompatibility.Project(type, context, new() { Value = "example:use" }).Observation)];
            _closure = DotNetCompositeTypeFacts.EmitForArtifacts([root], new HashSet<SubjectId>(), context, contribution);
            _result = new ScreenplayDefinitionGenerator().Generate(
                [contribution with { Facts = [.. contribution.Facts, .. _closure.Facts] }],
                new ScreenplayGenerationOptions { Domain = "Shapes" });
        });
    }

    [Fact] void should_end_every_walk() => _ended.ShouldBeTrue();
    [Fact] void should_name_the_first_repeating_element() => Described(_uses.Select(use => use.Definition.Type)).ShouldEqual(
        "Collection,Named Node;Collection,Named Node;Collection,Collection,Named Node;Collection,Optional,Named Optional;" +
        "Collection,Named Node;Collection,Named Second;Collection,Named Growing");
    [Fact] void should_observe_the_same_shapes_when_projecting() => Described(_projected).ShouldEqual(Described(_uses.Select(use => use.Definition.Type)));
    [Fact] void should_agree_with_the_legacy_references() => _legacy
        .Where(property => property.Name != "matrix")
        .Select(property => (property.Type.Name, property.Type.Subject, property.Type.IsCollection))
        .ShouldEqual(_uses.Where(use => use.Definition.Member.Name != "matrix")
            .Select(use => (use.Definition.Type.Name, use.Definition.Type.ObservedTypeSubject, true)));
    [Fact] void should_keep_the_members_in_source_order() => _uses.Select(use => use.Definition.Member.Name).ShouldEqual(_members);
    [Fact] void should_declare_the_repeating_type_as_a_composite() => _result.Source.ShouldContain("type Node\n");
    [Fact] void should_only_report_existing_shape_and_binding_limits() => _result.Diagnostics
        .Select(diagnostic => diagnostic.Code)
        .Distinct()
        .Order(StringComparer.Ordinal)
        .ShouldEqual(
            GenerationDiagnosticCodes.MissingTypeUseTarget,
            GenerationDiagnosticCodes.UnsupportedTypeUseShape,
            GenerationDiagnosticCodes.IncompleteArtifactMember);

    static string Described(IEnumerable<TypeUseDefinition> types) =>
        string.Join(';', types.Select(type => $"{string.Join(',', type.Shape)} {type.Name}"));
}
