// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.for_DotNetEnumConceptFacts;

public class when_an_atomic_enum_is_used_only_in_a_collection : given.an_atomic_enum_application
{
    readonly Dictionary<string, GeneratedScreenplayDefinition> _generated = [];

    void Because()
    {
        foreach (var collection in new[] { "List<Priority>?", "Priority[]?", "List<Priority>", "Priority[]" })
        {
            var project = EnumCommand("public enum Priority { High, Low }", $"{collection} Items");
            _generated[collection] = Generate(DotNetEnumConceptFacts.AddToAtomic(new([project]), AtomicCommand(project)));
        }
    }

    [Theory]
    [InlineData("List<Priority>?")]
    [InlineData("Priority[]?")]
    [InlineData("List<Priority>")]
    [InlineData("Priority[]")]
    void should_generate_without_errors(string collection) =>
        _generated[collection].Diagnostics.Where(diagnostic => diagnostic.Severity == GenerationDiagnosticSeverity.Error)
            .Select(diagnostic => diagnostic.Code).ShouldBeEmpty();

    [Theory]
    [InlineData("List<Priority>?", true)]
    [InlineData("Priority[]?", true)]
    [InlineData("List<Priority>", false)]
    [InlineData("Priority[]", false)]
    void should_bind_the_collection_to_the_enum_concept(string collection, bool optional)
    {
        var artifacts = _generated[collection].Graph.Artifacts;
        var concept = artifacts.Single(artifact => artifact.Key.Kind == ArtifactKind.Concept);
        var type = artifacts.Single(artifact => artifact.Key.Kind == ArtifactKind.Command).Variants.Single().Definition.Properties.Single().Type;
        (type.Subject, type.IsCollection, type.IsOptional).ShouldEqual(((SubjectId?)concept.Key.Subject, true, optional));
    }
}
