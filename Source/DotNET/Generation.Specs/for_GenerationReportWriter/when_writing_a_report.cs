// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using System.Text;

namespace Cratis.Screenplay.Generation.for_GenerationReportWriter;

public class when_writing_a_report : given.a_report
{
    static readonly string _expected = """
        {"adapters":[{"category":"applicationFramework","considered":true,"disposition":"reportOnly","executed":true,"id":"arc","outcome":"admitted","probeEvidence":[],"probed":true,"sourceLanguage":"cSharp","version":"1.0.0"}],"facts":[{"disposition":"represented","evidence":{"adapter":{"id":"arc","version":"1.0.0"},"source":{"document":"authored","endColumn":3,"endLine":2,"file":{"path":"B.cs","project":"Shop"},"startColumn":1,"startLine":1},"strength":"exact"},"family":"artifact","id":"f1","origin":"direct","producer":{"adapter":{"id":"arc","version":"1.0.0"}},"purpose":"businessMeaning","realizationFiles":["a.cs","b.cs"],"subject":"Shop:Café \"Q\""},{"disposition":"notRepresented","evidence":{"adapter":{"id":"arc","version":"1.0.0"},"strength":"conventional"},"family":"relationship","id":"f2","origin":"direct","producer":{"adapter":{"id":"arc","version":"1.0.0"}},"purpose":"businessMeaning","realizationFiles":[],"subject":"Shop:Other"}],"fingerprints":{"generatedSource":{"algorithm":"play-utf8-sha256","value":"{{A}}","version":1},"realization":{"algorithm":"realization-jcs-sha256","value":"{{B}}","version":2}},"observations":[{"category":"uncertainty","code":"GEN0039","disposition":"notRepresented","facts":["f1","f2"],"id":"{{C}}","outcome":"unsupported","producer":{"stage":"lowering"},"purpose":"businessMeaning","severity":"warning","subject":"Shop:Other"}],"projects":[{"id":"Shop"}],"rules":[],"schema":"cratis.screenplay.generation.report","schemaVersion":"0.4"}
        """.Replace("{{A}}", new string('a', 64), StringComparison.Ordinal)
        .Replace("{{B}}", new string('b', 64), StringComparison.Ordinal)
        .Replace("{{C}}", new string('c', 64), StringComparison.Ordinal);

    ImmutableArray<byte> _bytes;
    ImmutableArray<byte> _permuted;
    ImmutableArray<byte> _withMeaning;

    void Because()
    {
        var report = Create();
        _bytes = GenerationReportWriter.Write(report);
        var attribute = DefinitionOf(("name", Text("sensitive")), ("reason", Text(" line 1\nline 2 ")));
        var literal = DefinitionOf(("kind", Text("text")), ("value", Text(" line 1\nline 2 ")));
        var step = DefinitionOf(("phase", Text("when")), ("kind", Text("command")), ("artifact", Text("Register")), ("values", ItemsOf(DefinitionOf(("name", Text("owner")), ("value", literal)))));
        var specification = new GenerationReportMeaning
        {
            Id = "specification:Accounts.Opening.Register.Example", Kind = "specification", SliceKind = "stateChange",
            Definition = DefinitionOf(("steps", ItemsOf(step)))
        };
        _withMeaning = GenerationReportWriter.Write(WithMeaning(specification, Concept(attribute, DefinitionOf(("name", Text("pii"))), attribute)));
        _permuted = GenerationReportWriter.Write(report with
        {
            Adapters = [.. report.Adapters.Reverse().Select(adapter => adapter with { ProbeEvidence = [.. adapter.ProbeEvidence.Reverse()] })],
            Facts = [.. report.Facts.Reverse().Select(fact => fact with { RealizationFiles = [.. fact.RealizationFiles.Reverse()] })],
            Observations = [.. report.Observations.Reverse().Select(observation => observation with { Facts = [.. observation.Facts.Reverse()] })],
            Projects = [.. report.Projects.Reverse()],
            Rules = [.. report.Rules.Reverse()]
        });
    }

    [Fact] void should_write_the_canonical_bytes() => Encoding.UTF8.GetString(_bytes.AsSpan()).ShouldEqual(_expected);
    [Fact] void should_not_start_with_a_byte_order_mark() => _bytes.AsSpan().StartsWith(Encoding.UTF8.Preamble).ShouldBeFalse();
    [Fact] void should_write_identical_bytes_for_permuted_arrays() => _bytes.AsSpan().SequenceEqual(_permuted.AsSpan()).ShouldBeTrue();

    [Fact]
    void should_write_canonical_meaning_bytes() => Encoding.UTF8.GetString(_withMeaning.AsSpan()).ShouldEqual(_expected.Replace(
        "}},\"observations\":",
        """},"semantic":{"algorithm":"meaning-jcs-sha256","value":"{{D}}","version":1}},"meaning":[{"definition":{"attributes":[{"name":"pii"},{"name":"sensitive","reason":" line 1\nline 2 "}],"type":"String","validations":[]},"id":"concept:Email","kind":"concept"},{"definition":{"steps":[{"artifact":"Register","kind":"command","phase":"when","values":[{"name":"owner","value":{"kind":"text","value":" line 1\nline 2 "}}]}]},"id":"specification:Accounts.Opening.Register.Example","kind":"specification","sliceKind":"stateChange"}],"observations": """.TrimEnd().Replace("{{D}}", new string('d', 64), StringComparison.Ordinal),
        StringComparison.Ordinal).Replace(",\"projects\":", ",\"omissions\":[],\"projects\":", StringComparison.Ordinal));
}
