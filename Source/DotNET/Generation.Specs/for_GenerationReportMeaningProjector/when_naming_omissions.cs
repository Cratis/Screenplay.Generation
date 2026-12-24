// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Screenplay.Diagnostics;
using Cratis.Screenplay.Syntax;

namespace Cratis.Screenplay.Generation.for_GenerationReportMeaningProjector;

public class when_naming_omissions : given.a_meaning_projection
{
    static readonly IReadOnlyDictionary<string, (string Name, string Written)> _cases = new Dictionary<string, (string, string)>(StringComparer.Ordinal)
    {
        ["ordinary"] = ("Managers", "Managers"),
        ["decomposed"] = ("Cafe\u0301", "Caf\u00e9"),
        ["control"] = ("Man\u0001agers", @"Man\u0001agers"),
        ["trailing-space"] = ("Managers \u00a0 ", @"Managers\u0020\u00A0\u0020"),
        ["lone-surrogate"] = ("Man\udc00agers", @"Man\uDC00agers"),
        ["surrogate-pair"] = ("Man\ud83d\ude00", "Man\ud83d\ude00"),
        ["noncharacter"] = ("Man\ufffeagers", @"Man\uFFFEagers")
    };

    Dictionary<string, Projection> _declarations = null!;
    Dictionary<string, Projection> _containers = null!;

    public static IEnumerable<TheoryDataRow<string>> Cases => _cases.Keys.Select(name => new TheoryDataRow<string>(name));

    void Because()
    {
        var policy = new ScreenplayCompiler().Compile("domain Sales\n\npolicy Managers\n  require role \"Manager\"\n").Value!.Policies.Single();
        _declarations = _cases.ToDictionary(entry => entry.Key, entry => Project(Baseline() with { Policies = [policy with { Name = entry.Value.Name }] }), StringComparer.Ordinal);
        _containers = _cases.ToDictionary(
            entry => entry.Key,
            entry => Project(Baseline() with { Modules = [new(entry.Value.Name, [], [], SourceLocation.Start)] }),
            StringComparer.Ordinal);
    }

    [Theory]
    [MemberData(nameof(Cases))]
    void should_write_the_declaration_name(string name) => _declarations[name].Omissions.ShouldContain($"policy:{_cases[name].Written}");

    [Theory]
    [MemberData(nameof(Cases))]
    void should_write_the_container_name(string name) => _containers[name].Omissions.ShouldContain($"module:{_cases[name].Written}");
}
