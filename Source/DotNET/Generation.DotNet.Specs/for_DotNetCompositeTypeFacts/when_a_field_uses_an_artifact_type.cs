// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.for_DotNetCompositeTypeFacts;

public class when_a_field_uses_an_artifact_type : given.a_field_type_closure
{
    DotNetCompositeTypeClosure _result;
    SubjectId _owner;

    void Because()
    {
        var project = ProjectWith("""
            using System.Collections.Generic;
            namespace Shapes;
            public sealed record Travel(List<Movement> Movements);
            public sealed record Movement(int Distance);
            """);
        _owner = project.SubjectForType(TypeIn(project, "Travel"));
        _result = Emit(project, "Travel", "Movement");
    }

    [Fact] void should_report_an_artifact_used_as_field_type() => _result.Diagnostics
        .Select(_ => (_.Code, _.Severity, _.Outcome, _.Subject)).Single()
        .ShouldEqual((DotNetFieldTypeDiagnosticCodes.ArtifactUsedAsFieldType, GenerationDiagnosticSeverity.Warning, (GenerationDiagnosticOutcome?)GenerationDiagnosticOutcome.Unsupported, (SubjectId?)_owner));
    [Fact] void should_not_nominate_the_artifact_as_a_composite() => _result.Facts.ShouldBeEmpty();
}
