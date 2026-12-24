// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Screenplay.Generation.for_GenerationReport.given;

namespace Cratis.Screenplay.Generation.for_GenerationReport;

public class when_an_omitted_container_has_an_unwritable_name : a_report_fixture
{
    static readonly IReadOnlyDictionary<string, (string Module, string Feature, string Slice, string Omission)> _cases = new Dictionary<string, (string, string, string, string)>(StringComparer.Ordinal)
    {
        ["ordinary"] = ("Accounts", "Opening", "Overview", "slice:Accounts.Opening.Overview"),
        ["decomposed-module"] = ("Cafe\u0301", "Opening", "Overview", "module:Caf\u00e9"),
        ["decomposed-feature"] = ("Accounts", "Cafe\u0301", "Overview", "feature:Accounts.Caf\u00e9"),
        ["decomposed-slice"] = ("Accounts", "Opening", "Cafe\u0301", "slice:Accounts.Opening.Caf\u00e9")
    };

    // The generated document does not verify with these names, so there is no meaning and nothing to omit.
    static readonly IReadOnlyDictionary<string, string> _unverifiable = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["control"] = "Over\nview",
        ["trailing-space"] = "Overview\u00a0",
        ["lone-surrogate"] = "Over\ud800view",
        ["noncharacter"] = "Over\ufffeview"
    };

    IReadOnlyDictionary<string, GenerationReportResult> _results = null!;
    IReadOnlyDictionary<string, GenerationReportResult> _unverified = null!;

    public static IEnumerable<TheoryDataRow<string>> Cases => _cases.Keys.Select(name => new TheoryDataRow<string>(name));

    public static IEnumerable<TheoryDataRow<string>> Unverifiable => _unverifiable.Keys.Select(name => new TheoryDataRow<string>(name));

    void Because()
    {
        _results = _cases.ToDictionary(
            entry => entry.Key,
            entry => Report(WithFacts(DroppedQuery(entry.Value.Module, entry.Value.Feature, entry.Value.Slice))),
            StringComparer.Ordinal);
        _unverified = _unverifiable.ToDictionary(
            entry => entry.Key,
            entry => Report(WithFacts(DroppedQuery("Accounts", "Opening", entry.Value))),
            StringComparer.Ordinal);
    }

    [Theory]
    [MemberData(nameof(Unverifiable))]
    void should_report_an_unverifiable_document(string name) => _unverified[name].Report.ShouldNotBeNull();

    [Theory]
    [MemberData(nameof(Cases))]
    void should_not_refuse_the_report(string name) => _results[name].Refusals.Select(refusal => refusal.Message).ShouldBeEmpty();

    [Theory]
    [MemberData(nameof(Cases))]
    void should_verify_the_meaning(string name) => _results[name].Report?.Fingerprints.Semantic.ShouldNotBeNull();

    [Theory]
    [MemberData(nameof(Cases))]
    void should_list_the_omission(string name) => (_results[name].Report?.Omissions.Select(omission => omission.Id) ?? []).ShouldContain(_cases[name].Omission);

    // A query without a return relationship is dropped, which leaves its slice, feature and module empty.
    GenerationFact[] DroppedQuery(string module, string feature, string slice) =>
    [
        .. Artifact(ArtifactKind.Query, "AllAccounts", "Overview", GenerationSliceKind.StateView, 1)
            .Select(fact => fact is ArtifactPlacementFact placement
                ? placement with { Placement = placement.Placement with { Module = module, Features = [feature], Slice = slice } }
                : fact)
    ];
}
