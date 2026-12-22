// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.for_DotNetEnumConceptFacts;

public class when_an_enum_is_used_only_by_a_nested_composite : given.an_enum_application
{
    SubjectId _priority;
    SubjectId _routing;
    AdapterContribution _withClosure;
    AdapterContribution _withoutClosure;
    GeneratedScreenplayDefinition _generated;

    ConceptRepresentationDefinition Representation => _withClosure.Facts.OfType<ConceptRepresentationFact>().Single().Definition;

    void Because()
    {
        var project = ProjectWith(true, new SourceFile("/workspace/Ordering/PlaceOrder.cs", """
            namespace Ordering;
            public sealed record PlaceOrder(Delivery Delivery);
            public sealed record Delivery(Routing Routing);
            public sealed record Routing(Priority[] Priorities);
            public enum Priority { Normal = 1, Urgent = 9 }
            """));
        var root = TypeNamed(project.Compilation, "Ordering.PlaceOrder");
        _priority = project.SubjectForType(TypeNamed(project.Compilation, "Ordering.Priority"));
        _routing = project.SubjectForType(TypeNamed(project.Compilation, "Ordering.Routing"));
        var context = new DotNetAnalysisContext([project]);
        var command = Command(project);
        var members = DotNetTypeUseFacts.Emit(root, command.Definition.Key, context, command.Evidence);
        var contribution = new AdapterContribution
        {
            Adapter = Adapter,
            Facts = [command with { Definition = command.Definition with { Properties = [] } }, .. members]
        };
        var closure = DotNetCompositeTypeFacts.Emit([root], new HashSet<SubjectId>(), context, Adapter);
        _withoutClosure = DotNetEnumConceptFacts.AddTo(context, contribution);
        _withClosure = DotNetEnumConceptFacts.AddTo(context, contribution with
        {
            Facts = [.. contribution.Facts, .. closure.Facts],
            Diagnostics = [.. contribution.Diagnostics, .. closure.Diagnostics]
        });
        _generated = Generate(_withClosure);
    }

    [Fact] void should_not_nominate_the_enum_without_its_field_observation() => _withoutClosure.Facts.OfType<ConceptRepresentationFact>().ShouldBeEmpty();

    [Fact] void should_nominate_the_exact_enum_concept() => _withClosure.Facts.OfType<ArtifactFact>()
        .Single(fact => fact.Definition.Key.Kind == ArtifactKind.Concept).Subject.ShouldEqual(_priority);

    [Fact] void should_emit_an_enumeration_representation_for_the_concept() =>
        (Representation.Concept, Representation.Kind).ShouldEqual((_priority, ConceptRepresentationKind.Enumeration));

    [Fact] void should_preserve_the_authored_member_names() => Representation.EnumerationValues.ShouldEqual("Normal", "Urgent");

    [Fact] void should_preserve_the_authored_member_numbers() => Representation.EnumerationNumbers.ShouldEqual(1, 9);

    [Fact] void should_bind_the_composite_field_to_the_exact_enum_concept() => _generated.Graph.Artifacts
        .Single(artifact => artifact.Key.Subject == _routing && artifact.Key.Kind == ArtifactKind.CompositeType)
        .Variants.Single().Definition.Properties.Single(property => property.Name == "priorities").Type.ShouldEqual(new TypeReferenceDefinition
        {
            Subject = _priority,
            Name = "Priority",
            TargetArtifactKind = ArtifactKind.Concept,
            IsCollection = true
        });

    [Fact] void should_compile_the_nested_enum_field() => _generated.IsSuccess.ShouldBeTrue();

    [Fact] void should_not_report_unresolved_type_diagnostics() => _generated.Diagnostics.ShouldBeEmpty();
}
