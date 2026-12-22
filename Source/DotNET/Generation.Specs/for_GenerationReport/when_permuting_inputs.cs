// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_GenerationReport;

public class when_permuting_inputs : given.a_report_fixture
{
    GenerationReportResult _forward = null!;
    GenerationReportResult _reverse = null!;

    void Because()
    {
        var second = new AdapterIdentity { Id = "adapter:second", Version = "2.0.0" };
        GenerationFact[] firstFacts = [.. Event("AccountOpened", "Open"), .. AllKinds()];
        var secondFacts = Event("FundsDeposited", "Deposit", Property("amount", "Decimal"))
            .Select(fact => fact with { Evidence = fact.Evidence with { Adapter = second } }).ToArray();
        GenerationDiagnostic[] notes = [ContributionNote, ContributionNote with { Code = "TEST0002" }];
        _forward = Report(Snapshot(Completed(Adapter, firstFacts, notes), Completed(second, secondFacts, notes)));
        _reverse = Report(Snapshot(
            Completed(second, [.. secondFacts.Reverse()], [.. notes.Reverse()]),
            Completed(Adapter, [.. firstFacts.Reverse()], [.. notes.Reverse()])));
    }

    [Fact] void should_produce_identical_canonical_bytes() => (_forward.Report is not null && _forward.CanonicalBytes.AsSpan().SequenceEqual(_reverse.CanonicalBytes.AsSpan())).ShouldBeTrue();
    [Fact] void should_produce_identical_fingerprints() => Fingerprints(_reverse).ShouldEqual(Fingerprints(_forward));
    [Fact] void should_keep_the_links() => Links(_reverse).OrderBy(link => link.Key, StringComparer.Ordinal).ShouldEqual(Links(_forward).OrderBy(link => link.Key, StringComparer.Ordinal));
    [Fact] void should_keep_the_meaning() => Meaning(_reverse).GetRawText().ShouldEqual(Meaning(_forward).GetRawText());
}
