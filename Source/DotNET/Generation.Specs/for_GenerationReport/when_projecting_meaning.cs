// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Cratis.Screenplay.Generation.for_GenerationReport;

public class when_projecting_meaning : given.a_report_fixture
{
    GenerationReportResult _result = null!;

    void Because() => _result = Report(WithFacts(AllKinds()));

    [Fact]
    void should_report_all_supported_kinds() => Meaning(_result).EnumerateArray().Select(item => item.GetProperty("kind").GetString())
        .ShouldContainOnly([.. Enum.GetValues<ArtifactKind>().Where(LoweringSupport.CanLower).Select(kind => JsonNamingPolicy.CamelCase.ConvertName(kind.ToString())), "concept", "type", "specification"]);

    [Theory]
    [InlineData("concept", "Status", null, """{"attributes":[],"type":"Enum","validations":[{"message":"Status is invalid","predicate":"BeValidStatus","property":"value"}],"values":[{"name":"open","number":2},{"name":"closed","number":7}]}""")]
    [InlineData("type", "Contact", null, """{"properties":[{"name":"email","type":"String"}]}""")]
    [InlineData("event", "Accounts.Opening.Register.Registered", "stateChange", """{"properties":[{"name":"contact","type":"Contact"}]}""")]
    [InlineData("readModel", "Accounts.Opening.View.Account", "stateView", """{"properties":[{"name":"owner","type":"String"}]}""")]
    [InlineData("query", "Accounts.Opening.View.GetAccount", "stateView", """{"parameters":[{"name":"owner","type":"String"}],"returns":{"type":"Account"}}""")]
    [InlineData("reducer", "Accounts.Opening.View.UpdateAccount", "stateView", """{"readModel":"Account","rules":[{"event":"Registered"}]}""")]
    [InlineData("command", "Accounts.Opening.Register.Register", "stateChange", """{"produces":[{"event":"Registered"}],"properties":[{"name":"owner","type":"String"}],"reads":[{"readModel":"Account","sourceMember":"owner"}],"validations":[{"message":"Owner is invalid","predicate":"BeValidOwner","property":"owner"}]}""")]
    [InlineData("specification", "Accounts.Opening.Register.Registration", "stateChange", """{"steps":[{"artifact":"Register","kind":"command","phase":"when","values":[{"name":"owner","value":{"kind":"text","value":"Ada"}}]},{"error":"Already registered","kind":"error","phase":"then"}]}""")]
    void should_map_the_declaration(string kind, string name, string? sliceKind, string definition)
    {
        var entry = Meaning(_result).EnumerateArray().Single(item => item.GetProperty("id").GetString() == $"{kind}:{name}");
        var actualSliceKind = entry.TryGetProperty("sliceKind", out var member) ? member.GetString() : null;
        (actualSliceKind, entry.GetProperty("definition").GetRawText()).ShouldEqual((sliceKind, definition));
    }

    [Fact]
    void should_fingerprint_the_canonical_meaning_array() => Semantic(_result).ShouldEqual(Convert.ToHexStringLower(SHA256.HashData(
        Encoding.UTF8.GetBytes("cratis.screenplay.generation.meaning/1\n" + Meaning(_result).GetRawText()))));
}
