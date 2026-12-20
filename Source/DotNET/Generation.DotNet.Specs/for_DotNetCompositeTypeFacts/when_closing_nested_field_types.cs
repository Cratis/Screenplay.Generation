// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.for_DotNetCompositeTypeFacts;

public class when_closing_nested_field_types : given.a_field_type_closure
{
    DotNetCompositeTypeClosure _result;
    DotNetProjectCompilation _project;

    void Because()
    {
        _project = ProjectWith("""
            using System;
            using System.Collections.Generic;
            namespace Shapes;
            public sealed record IncidentLogged(Guid Id, Contact Contact);
            public sealed record Contact(string Name, Address? Address, IReadOnlyList<Phone> Phones);
            public sealed record Address(string City);
            public sealed record Phone(string Number);
            """);
        _result = Emit(_project, "IncidentLogged");
    }

    [Theory]
    [InlineData("Address")]
    [InlineData("Contact")]
    [InlineData("Phone")]
    void should_nominate_each_composite_once(string name) => _result.Facts.OfType<ArtifactFact>()
        .Count(_ => _.Definition.Name == name && _.Definition.Key.Kind == ArtifactKind.CompositeType && _.Subject == _project.SubjectForType(TypeIn(_project, name)))
        .ShouldEqual(1);
    [Fact] void should_order_facts_by_subject_and_id() => _result.Facts.Select(_ => _.Id.Value)
        .ShouldEqual(_result.Facts.OrderBy(_ => _.Subject.Value, StringComparer.Ordinal).ThenBy(_ => _.Id.Value, StringComparer.Ordinal).Select(_ => _.Id.Value));
    [Theory]
    [InlineData("address", "Address", TypeUseShapeKind.Optional)]
    [InlineData("phones", "Phone", TypeUseShapeKind.Collection)]
    void should_emit_member_type_uses_with_exact_shapes(string member, string type, TypeUseShapeKind wrapper)
    {
        var use = _result.Facts.OfType<ArtifactMemberTypeUseFact>().Single(_ => _.Definition.Member.Name == member).Definition.Type;
        use.ObservedTypeSubject.ShouldEqual(_project.SubjectForType(TypeIn(_project, type)));
        use.Shape.ShouldEqual([wrapper, TypeUseShapeKind.Named]);
    }

    [Fact] void should_not_nominate_the_root() => _result.Facts.Any(_ => _.Subject == _project.SubjectForType(TypeIn(_project, "IncidentLogged"))).ShouldBeFalse();
    [Fact] void should_not_report_supported_types() => _result.Diagnostics.ShouldBeEmpty();
}
