// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.RegularExpressions;

namespace Cratis.Screenplay.Generation.for_GenerationReport;

public partial class when_queries_in_one_slice_share_a_name : given.a_colliding_fixture
{
    GenerationReportResult _result = null!;
    GeneratedScreenplayDefinition _definition = null!;

    AdapterRunSnapshot _snapshot = null!;

    void Establish()
    {
        _snapshot = WithFacts(Colliding());
        _definition = Generator.Generate(_snapshot, Options);
    }

    void Because() => _result = Report(_snapshot);

    [Fact] void should_not_refuse_the_report() => _result.Refusals.ShouldBeEmpty();
    [Fact] void should_have_a_semantic_fingerprint() => _result.Report!.Fingerprints.Semantic.ShouldNotBeNull();

    [Fact]
    void should_give_each_query_its_own_suffixed_id() =>
        Entries(_result, "query").Select(Id).Distinct().Count(id => SuffixedQueryId().IsMatch(id)).ShouldEqual(2);

    [Fact]
    void should_return_the_definition_unchanged() =>
        (_result.Definition.Source, AdapterRunProjection(_result.Definition.Diagnostics))
            .ShouldEqual((_definition.Source, AdapterRunProjection(_definition.Diagnostics)));

    [GeneratedRegex(@"\Aquery:[\w.]+\.All~[0-9a-f]{64}\z", RegexOptions.NonBacktracking)]
    private static partial Regex SuffixedQueryId();
}
