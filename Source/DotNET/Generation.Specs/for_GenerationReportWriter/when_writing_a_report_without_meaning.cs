// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;

namespace Cratis.Screenplay.Generation.for_GenerationReportWriter;

public class when_writing_a_report_without_meaning : given.a_report
{
    (bool Meaning, bool Semantic) _present;

    void Because()
    {
        using var document = JsonDocument.Parse(GenerationReportWriter.Write(Create()).AsMemory());
        var root = document.RootElement;
        _present = (root.TryGetProperty("meaning", out _), root.GetProperty("fingerprints").TryGetProperty("semantic", out _));
    }

    [Fact] void should_omit_the_new_members() => _present.ShouldEqual((false, false));
}
