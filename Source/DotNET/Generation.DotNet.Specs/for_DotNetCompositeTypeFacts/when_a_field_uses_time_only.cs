// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.for_DotNetCompositeTypeFacts;

public class when_a_field_uses_time_only : given.a_field_type_closure
{
    DotNetCompositeTypeClosure _result;
    SubjectId _owner;

    void Because()
    {
        var project = ProjectWith("""
            namespace Shapes;
            public sealed record Stop(System.TimeOnly Time);
            """);
        _owner = project.SubjectForType(TypeIn(project, "Stop"));
        _result = Emit(project, "Stop");
    }

    [Fact] void should_report_an_unsupported_field_type() => _result.Diagnostics
        .Select(_ => (_.Code, _.Severity, _.Outcome, _.Subject)).Single()
        .ShouldEqual((DotNetFieldTypeDiagnosticCodes.UnsupportedFieldType, GenerationDiagnosticSeverity.Warning, (GenerationDiagnosticOutcome?)GenerationDiagnosticOutcome.Unsupported, (SubjectId?)_owner));
    [Fact] void should_locate_the_unsupported_property() => (_result.Diagnostics.Single().Source?.StartLine).ShouldEqual((int?)2);
    [Fact] void should_not_nominate_a_time_only_type() => _result.Facts.ShouldBeEmpty();
}
