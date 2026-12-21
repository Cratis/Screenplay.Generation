// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_GenerationFactDerivation;

public class when_an_explicit_binding_selects_a_dual_role_subject : given.a_derivation
{
    GenerationDerivationSnapshot _result;
    GenerationDerivationSnapshot _unbound;
    ArtifactKey _target;
    FactId _explicitBinding;

    void Because()
    {
        var movement = new SubjectId { Value = "dotnet://Ordering/Events.Movement" };
        var declaration = Concept(movement, "movement", "Movement");
        var occurrence = declaration with
        {
            Definition = declaration.Definition with { Key = declaration.Definition.Key with { Kind = ArtifactKind.Event } }
        };
        _target = occurrence.Definition.Key with { Kind = ArtifactKind.CompositeType };
        var composite = occurrence with
        {
            Id = new() { Value = "concepts:movement-value" },
            Definition = occurrence.Definition with { Key = _target }
        };
        var use = TypeUse("movements", movement, "movement-use", TypeUseShapeKind.Collection, TypeUseShapeKind.Named);
        var binding = new TypeUseBindingFact
        {
            Id = new() { Value = "application:movement-binding" },
            Subject = use.Subject,
            Evidence = use.Evidence,
            Definition = new() { Member = use.Definition.Member, Target = _target }
        };
        _explicitBinding = binding.Id;
        var facts = new GenerationFact[] { CommandDeclaration(), MemberDeclaration("movements", 0, "movement-member"), use, occurrence, composite };
        _result = Derive([.. facts, binding]);
        _unbound = Derive(facts);
    }

    [Fact] void should_not_report_conflicting_targets() => _result.Diagnostics.ShouldBeEmpty();
    [Fact] void should_resolve_the_exact_composite() => _result.Facts.Select(record => record.Fact)
        .OfType<TypeUseBindingFact>().Single().Definition.Target.ShouldEqual(_target);
    [Fact] void should_not_choose_a_role_without_a_binding() => _unbound.Facts.ShouldBeEmpty();
    [Fact] void should_report_the_unbound_roles_as_an_error() => _unbound.Diagnostics
        .Select(diagnostic => (diagnostic.Code, diagnostic.Severity)).Single()
        .ShouldEqual((GenerationDiagnosticCodes.ConflictingTypeUseTarget, GenerationDiagnosticSeverity.Error));

    [Fact] void should_keep_the_explicit_binding_in_lineage() => _result.Facts.Single().Lineage!.Inputs.ShouldContain(_explicitBinding);
}
