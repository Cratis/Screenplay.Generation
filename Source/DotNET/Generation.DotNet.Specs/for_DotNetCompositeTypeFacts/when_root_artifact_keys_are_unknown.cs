// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.for_DotNetCompositeTypeFacts;

public class when_root_artifact_keys_are_unknown : given.a_field_type_closure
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

    [Fact] void should_retain_the_warning_without_exact_keys() => _result.Diagnostics
        .Select(diagnostic => (diagnostic.Code, diagnostic.Severity, diagnostic.Outcome, diagnostic.Subject)).Single()
        .ShouldEqual((DotNetFieldTypeDiagnosticCodes.ArtifactUsedAsFieldType, GenerationDiagnosticSeverity.Warning, (GenerationDiagnosticOutcome?)GenerationDiagnosticOutcome.Unsupported, (SubjectId?)_owner));

    [Fact] void should_not_nominate_the_composite_without_exact_keys() => _result.Facts.ShouldBeEmpty();
}
