// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.for_DotNetEnumConceptFacts;

public class when_an_atomic_enum_target_is_omitted : given.an_atomic_enum_application
{
    SubjectId _priority = null!;
    DotNetProjectCompilation _project = null!;
    AdapterContribution _contribution = null!;
    GeneratedScreenplayDefinition _generated = null!;

    void Establish()
    {
        _project = ProjectWith(true,
            new SourceFile("/workspace/Ordering/Priority.cs", "namespace Ordering; public enum Priority { Normal = 1, AlsoNormal = 1 }"),
            new SourceFile("/workspace/Ordering/PlaceOrder.cs", "namespace Ordering; public record PlaceOrder(Priority Primary, Priority? Secondary);"));
        _priority = _project.SubjectForType(TypeNamed(_project.Compilation, "Ordering.Priority"));
    }

    void Because()
    {
        _contribution = DotNetEnumConceptFacts.AddToAtomic(new([_project]), AtomicCommand(_project, RegisteredConcept(_project, "Ordering.Priority")));
        _generated = Generate(_contribution);
    }

    [Fact] void should_omit_the_target_for_each_exact_member_use() => _contribution.Facts.OfType<TypeUseTargetOmittedFact>()
        .Select(fact => fact.Definition.Member)
        .ShouldContainOnly([.. _contribution.Facts.OfType<ArtifactMemberTypeUseFact>().Select(fact => fact.Definition.Member)]);

    [Fact] void should_not_retain_the_registered_enum_with_unrepresentable_numbering() =>
        _contribution.Facts.OfType<ArtifactDeclarationFact>().Any(fact => fact.Subject == _priority).ShouldBeFalse();

    [Fact] void should_generate_without_a_missing_target() => _generated.IsSuccess.ShouldBeTrue();

    [Fact] void should_report_one_numbering_diagnostic_for_both_uses() =>
        _generated.Diagnostics.Count(diagnostic => diagnostic.Code == DotNetEnumDiagnosticCodes.EnumNumbersNotPreserved).ShouldEqual(1);
}
