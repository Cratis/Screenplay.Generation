// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_GenerationFactDerivation;

public class when_closing_nested_field_types : given.a_derivation
{
    GenerationDerivationSnapshot _forward;
    GenerationDerivationSnapshot _reverse;

    void Because()
    {
        var facts = Closure();
        _forward = Derive(facts);
        _reverse = Derive([.. facts.Reverse()]);
    }

    [Theory]
    [InlineData("contact", "Contact")]
    [InlineData("address", "Address")]
    [InlineData("phones", "Phone")]
    void should_bind_to_the_exact_composite(string member, string target) => _forward.Facts
        .Select(_ => _.Fact).OfType<TypeUseBindingFact>().Single(_ => _.Definition.Member.Name == member)
        .Definition.Target.ShouldEqual(new ArtifactKey { Subject = SubjectOf(target), Kind = ArtifactKind.CompositeType });
    [Fact] void should_not_report_diagnostics() => _forward.Diagnostics.ShouldBeEmpty();
    [Fact] void should_derive_the_same_projection_for_permuted_inputs() => Projection(_reverse).ShouldEqual(Projection(_forward));

    internal static SubjectId SubjectOf(string name) => new() { Value = $"dotnet://Ordering/Values.{name}" };

    internal static GenerationFact[] Closure()
    {
        var contact = Composite("Contact");
        var contactUse = TypeUse("contact", contact.Subject, "contact-use");
        var address = TypeUse("address", SubjectOf("Address"), "address-use", TypeUseShapeKind.Optional, TypeUseShapeKind.Named);
        var phones = TypeUse("phones", SubjectOf("Phone"), "phones-use", TypeUseShapeKind.Collection, TypeUseShapeKind.Named);
        return
        [
            CommandDeclaration(),
            MemberDeclaration("contact", 0, "contact-member"),
            contactUse with { Definition = contactUse.Definition with { Type = contactUse.Definition.Type with { Name = "Contact" } } },
            contact with
            {
                Definition = contact.Definition with
                {
                    Properties =
                    [
                        new PropertyDefinition { Name = "address", Type = new TypeReferenceDefinition { Name = "Address", IsOptional = true } },
                        new PropertyDefinition { Name = "phones", Type = new TypeReferenceDefinition { Name = "Phone", IsCollection = true } }
                    ]
                }
            },
            OnComposite(address, contact, "Address"),
            OnComposite(phones, contact, "Phone"),
            Composite("Address"),
            Composite("Phone")
        ];
    }

    static ArtifactFact Composite(string name)
    {
        var concept = Concept(SubjectOf(name), name, name);
        return concept with { Definition = concept.Definition with { Key = concept.Definition.Key with { Kind = ArtifactKind.CompositeType } } };
    }

    static ArtifactMemberTypeUseFact OnComposite(ArtifactMemberTypeUseFact use, ArtifactFact owner, string name) => use with
    {
        Subject = owner.Subject,
        Evidence = owner.Evidence,
        Definition = use.Definition with
        {
            Member = use.Definition.Member with { Artifact = owner.Definition.Key },
            Type = use.Definition.Type with { Name = name }
        }
    };
}
