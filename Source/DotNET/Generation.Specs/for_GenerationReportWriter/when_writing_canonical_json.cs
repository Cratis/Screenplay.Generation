// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using System.Text.Json;
using Cratis.Screenplay.Generation.for_GenerationReport.given;

namespace Cratis.Screenplay.Generation.for_GenerationReportWriter;

public class when_writing_canonical_json : given.a_report
{
    ImmutableArray<byte> _withoutMeaning;
    ImmutableArray<byte> _withMeaning;

    void Because()
    {
        _withoutMeaning = GenerationReportWriter.Write(Create());
        _withMeaning = GenerationReportWriter.Write(WithMeaning(Concept(
            DefinitionOf(("name", Text("sensitive")), ("reason", Text("Café \"quoted\"\nnext line"))))));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    void should_round_trip_through_an_rfc8785_canonicalizer(bool withMeaning)
    {
        var bytes = withMeaning ? _withMeaning : _withoutMeaning;
        using var document = JsonDocument.Parse(bytes.AsMemory());
        bytes.AsSpan().SequenceEqual(rfc8785_canonicalizer.Encode(document.RootElement)).ShouldBeTrue();
    }
}
