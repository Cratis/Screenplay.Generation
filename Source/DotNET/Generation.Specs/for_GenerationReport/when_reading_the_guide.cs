// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;
using Cratis.Screenplay.Generation.for_GenerationReport.given;

namespace Cratis.Screenplay.Generation.for_GenerationReport;

public class when_reading_the_guide : conformance_vectors
{
    byte[] _pinned = [];
    byte[] _example = [];

    void Establish() => _pinned = ReadVector(Path.Combine(VectorDirectory, "represented-with-loss")).Report;

    void Because()
    {
        var lines = File.ReadLines(Path.Combine(AppContext.BaseDirectory, "read-the-generation-report.md"));
        var json = lines.SkipWhile(line => line.Trim() != "```json").Skip(1).TakeWhile(line => line.Trim() != "```");
        using var document = JsonDocument.Parse(string.Join('\n', json));
        _example = rfc8785_canonicalizer.Encode(document.RootElement);
    }

    [Fact] void should_show_the_pinned_report_with_loss() => _example.ShouldEqual(_pinned);
}
