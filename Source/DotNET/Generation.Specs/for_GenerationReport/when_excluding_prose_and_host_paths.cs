// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_GenerationReport;

public class when_excluding_prose_and_host_paths : given.a_report_fixture
{
    GenerationReportResult _first = null!;
    GenerationReportResult _second = null!;

    void Because()
    {
        _first = Report(WithProse("first", "/Users/secret/Student.cs"));
        _second = Report(WithProse("second", "C:/other/Student.cs"));
    }

    [Theory]
    [InlineData("first-explanation")]
    [InlineData("first-message")]
    [InlineData("first-probe")]
    [InlineData("/Users/secret")]
    void should_not_contain(string sentinel) => Json(_first).Contains(sentinel, StringComparison.Ordinal).ShouldBeFalse();

    [Fact] void should_keep_canonical_bytes() => (_first.Report is not null && _first.CanonicalBytes.AsSpan().SequenceEqual(_second.CanonicalBytes.AsSpan())).ShouldBeTrue();
    [Fact] void should_keep_every_fingerprint() => Fingerprints(_first).ShouldEqual(Fingerprints(_second));
    [Fact] void should_present_the_message() => _first.Presentation.Select(entry => entry.Message).ShouldContain("first-message");

    AdapterRunSnapshot WithProse(string prefix, string path)
    {
        var facts = LegacyDocument("legacy-1", Document);
        var evidence = facts[0].Evidence;
        var source = evidence.Source! with { Path = path };
        facts[0] = facts[0] with { Evidence = evidence with { Source = source, Explanation = $"{prefix}-explanation" } };
        return Snapshot(Completed(Adapter, facts, [ContributionNote with { Message = $"{prefix}-message", Source = source }]) with
        {
            Probe = new AdapterProbeApplicable
            {
                Evidence = [new AdapterProbeEvidence { Description = $"{prefix}-probe", Source = source }]
            }
        });
    }
}
