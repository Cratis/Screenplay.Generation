// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.for_DotNetCompositeTypeFacts;

public class when_a_field_uses_an_enum_or_declared_concept : given.a_field_type_closure
{
    DotNetCompositeTypeClosure _result;

    void Because()
    {
        var project = ProjectWith("""
            namespace Shapes;
            public sealed record Registered(Status Status, Name Name);
            public enum Status { Active, Inactive }
            public sealed record Name(string Value);
            """);
        _result = Emit(project, new HashSet<SubjectId> { project.SubjectForType(TypeIn(project, "Name")) }, "Registered");
    }

    [Theory]
    [InlineData("Status")]
    [InlineData("Name")]
    void should_skip_types_nominated_separately(string name) => _result.Facts.OfType<ArtifactFact>().Any(_ => _.Definition.Name == name).ShouldBeFalse();
    [Fact] void should_not_report_skipped_types() => _result.Diagnostics.ShouldBeEmpty();
}
