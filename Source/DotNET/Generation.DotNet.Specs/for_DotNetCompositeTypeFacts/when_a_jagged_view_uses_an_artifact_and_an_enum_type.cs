// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.for_DotNetCompositeTypeFacts;

public class when_a_jagged_view_uses_an_artifact_and_an_enum_type : given.a_field_type_closure
{
    AdapterContribution _contribution;
    DotNetCompositeTypeClosure _closure;
    GeneratedScreenplayDefinition _result;

    void Because()
    {
        var project = ProjectWith("""
            namespace Shapes;
            public sealed record Travel(Movement[][] Movements, Color[][] Colors);
            public sealed record Movement(int Distance);
            public enum Color { Red, Green }
            """);
        var context = new DotNetAnalysisContext([project]);
        var travel = Root(project, "Travel", ArtifactKind.Event);
        var roots = new[] { travel, Root(project, "Movement", ArtifactKind.Event) };
        var members = TypeIn(project, "Travel").GetMembers().OfType<IPropertySymbol>()
            .Where(property => property.DeclaredAccessibility == Accessibility.Public)
            .ToDictionary(property => property.Name.ToLowerInvariant(), property => property.Type, StringComparer.Ordinal);
        GenerationFact OptedIn(GenerationFact fact) =>
            fact is ArtifactMemberTypeUseFact use && use.Definition.Member.Artifact == travel.Value &&
            DotNetTypeUseCompatibility.TryCreateLegacyJaggedArrayMember(members[use.Definition.Member.Name], context, use.Definition.Member, out var definition)
                ? use with { Definition = definition }
                : fact;
        _contribution = DotNetEnumConceptFacts.AddTo(context, new()
        {
            Adapter = Adapter,
            Facts = [.. roots.SelectMany(root => EmitEvent(root, project, context)).Select(OptedIn)]
        });
        _closure = DotNetCompositeTypeFacts.EmitForArtifacts(roots, new HashSet<SubjectId>(), context, _contribution);
        _result = new ScreenplayDefinitionGenerator().Generate(
            [_contribution with { Facts = [.. _contribution.Facts, .. _closure.Facts] }],
            new ScreenplayGenerationOptions { Domain = "Shapes" });
    }

    [Fact] void should_not_nominate_the_hidden_enum() => _contribution.Facts.OfType<ConceptRepresentationFact>().ShouldBeEmpty();
    [Fact] void should_not_bind_the_viewed_member() => _closure.Facts.OfType<TypeUseBindingFact>().ShouldBeEmpty();
    [Fact] void should_not_report_an_unsupported_shape() => _result.Diagnostics
        .Any(diagnostic => diagnostic.Code == GenerationDiagnosticCodes.UnsupportedTypeUseShape).ShouldBeFalse();
    [Fact] void should_print_the_compatibility_lowering() => _result.Source.ShouldContain("movements []\n        colors []");
}
