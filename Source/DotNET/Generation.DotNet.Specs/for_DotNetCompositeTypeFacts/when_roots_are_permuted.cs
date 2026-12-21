// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;

namespace Cratis.Screenplay.Generation.DotNet.for_DotNetCompositeTypeFacts;

public class when_roots_are_permuted : given.a_field_type_closure
{
    DotNetCompositeTypeClosure _forward;
    DotNetCompositeTypeClosure _reverse;

    void Because()
    {
        var project = ProjectWith("""
            using System;
            namespace Shapes;
            public sealed record Logged(Contact Contact, TimeOnly Time);
            public sealed record Reviewed(Contact Contact, Logged Logged);
            public sealed record Contact(string Name);
            """);
        _forward = Emit(project, "Logged", "Reviewed");
        _reverse = Emit(project, "Reviewed", "Logged");
    }

    [Fact] void should_emit_identical_facts_and_diagnostics() => JsonSerializer.Serialize(_reverse).ShouldEqual(JsonSerializer.Serialize(_forward));
}
