// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.for_DotNetEnumConceptFacts;

public class when_an_atomic_enum_name_conflicts : given.an_atomic_enum_application
{
    DotNetProjectCompilation _project = null!;
    SubjectId _priority = null!;
    AdapterContribution[] _contributions;
    GeneratedScreenplayDefinition[] _generated;

    void Establish()
    {
        _project = ProjectWith(true,
            new SourceFile("/workspace/Ordering/Priority.cs", "namespace Ordering; public enum Priority { High, Low }"),
            new SourceFile("/workspace/Ordering/OtherPriority.cs", "namespace Other; public record Priority(int Value);"),
            new SourceFile("/workspace/Ordering/PlaceOrder.cs", "namespace Ordering; public record PlaceOrder(Priority Priority, Other.Priority OtherPriority);"));
        _priority = _project.SubjectForType(TypeNamed(_project.Compilation, "Ordering.Priority"));
    }

    void Because()
    {
        _contributions =
        [
            DotNetEnumConceptFacts.AddToAtomic(new([_project]), AtomicCommand(_project)),
            DotNetEnumConceptFacts.AddToAtomic(new([_project]), AtomicCommand(_project, RegisteredConcept(_project, "Other.Priority")))
        ];
        _generated = [.. _contributions.Select(Generate)];
    }

    [Theory]
    [InlineData(0)] // Captured unbound name.
    [InlineData(1)] // Another concept with the same name.
    void should_nominate_the_enum_with_a_yield_diagnostic_linked_to_its_declaration(int index)
    {
        var declaration = _contributions[index].Facts.OfType<ArtifactDeclarationFact>().Single(fact => fact.Subject == _priority);
        declaration.Definition.NameConflictYield!.Diagnostic.Facts.ShouldContainOnly(declaration.Id);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    void should_leave_the_conflict_to_generation(int index) => _contributions[index].Diagnostics.ShouldBeEmpty();

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    void should_yield_when_generation_resolves_the_conflict(int index) =>
        _generated[index].Graph.Artifacts.Any(artifact => artifact.Key.Subject == _priority).ShouldBeFalse();

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    void should_report_the_enum_conflict_once(int index) =>
        _generated[index].Diagnostics.Count(diagnostic => diagnostic.Code == DotNetEnumDiagnosticCodes.EnumConceptNameConflict).ShouldEqual(1);
}
