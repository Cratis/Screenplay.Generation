// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;

namespace Cratis.Screenplay.Generation.DotNet.for_DotNetCompositeTypeFacts;

public class when_another_adapter_declares_a_composite_as_a_concept : given.a_field_type_closure
{
    (GeneratedScreenplayDefinition Inferred, GeneratedScreenplayDefinition Declared)[] _results = null!;

    void Because() => _results = [GeneratePair("PlainValue"), GeneratePair("NestedValue")];

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    void should_produce_the_same_source(int index) => _results[index].Inferred.Source.ShouldEqual(_results[index].Declared.Source);
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    void should_produce_the_same_graph(int index) => JsonSerializer.Serialize(_results[index].Inferred.Graph).ShouldEqual(JsonSerializer.Serialize(_results[index].Declared.Graph));
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    void should_produce_the_same_diagnostics(int index) => JsonSerializer.Serialize(_results[index].Inferred.Diagnostics).ShouldEqual(JsonSerializer.Serialize(_results[index].Declared.Diagnostics));
    [Fact] void should_compile_both_scenarios() => _results.All(result => result.Inferred.IsSuccess && result.Declared.IsSuccess).ShouldBeTrue();

    static (GeneratedScreenplayDefinition Inferred, GeneratedScreenplayDefinition Declared) GeneratePair(string type)
    {
        var project = ProjectWith($$"""
            namespace Shapes;
            public sealed record Recorded({{type}} Value);
            public sealed record PlainValue(string Text);
            public sealed record NestedValue(Detail Detail);
            public sealed record Detail(string Text);
            """);
        var context = new DotNetAnalysisContext([project]);
        var root = Root(project, "Recorded", ArtifactKind.Event);
        var subject = project.SubjectForType(TypeIn(project, type));
        var application = new AdapterContribution { Adapter = Adapter, Facts = EmitEvent(root, project, context) };
        var concept = ConceptContribution(type, subject);
        var generator = new ScreenplayDefinitionGenerator();
        return (Generate(new HashSet<SubjectId>()), Generate(new HashSet<SubjectId> { subject }));

        GeneratedScreenplayDefinition Generate(IReadOnlySet<SubjectId> declared)
        {
            var closure = DotNetCompositeTypeFacts.EmitForArtifacts([root], declared, context, application);
            return generator.Generate(
                [application with { Facts = [.. application.Facts, .. closure.Facts], Diagnostics = closure.Diagnostics }, concept],
                new ScreenplayGenerationOptions { Domain = "Shapes" });
        }
    }

    static AdapterContribution ConceptContribution(string name, SubjectId subject)
    {
        var adapter = new AdapterIdentity { Id = "concepts", Version = "1.0.0" };
        var evidence = new Evidence { Adapter = adapter, Strength = EvidenceStrength.Exact };
        return new AdapterContribution
        {
            Adapter = adapter,
            Facts =
            [
                new ArtifactFact
                {
                    Id = new() { Value = "concepts:value" }, Subject = subject, Evidence = evidence,
                    Definition = new() { Key = new() { Subject = subject, Kind = ArtifactKind.Concept }, Name = name }
                },
                new ConceptRepresentationFact
                {
                    Id = new() { Value = "concepts:primitive" }, Subject = subject, Evidence = evidence,
                    Definition = new() { Concept = subject, Kind = ConceptRepresentationKind.Primitive, Primitive = GenerationPrimitiveKind.Text }
                }
            ]
        };
    }
}
