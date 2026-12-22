// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_GenerationReport;

public class when_changing_only_realization : given.a_report_fixture
{
    GenerationReportResult _original = null!;
    Dictionary<string, GenerationReportResult> _changed = null!;

    void Because()
    {
        _original = Report(Realized());
        _changed = new(StringComparer.Ordinal)
        {
            ["evidence-line"] = Report(Realized(line: 6)),
            ["fact-id"] = Report(Realized(id: "legacy-x"))
        };
    }

    [Theory]
    [InlineData("evidence-line")]
    [InlineData("fact-id")]
    void should_change_the_realization_fingerprint(string change) =>
        (_changed[change].Report!.Fingerprints.Realization != _original.Report!.Fingerprints.Realization).ShouldBeTrue();

    [Theory]
    [InlineData("evidence-line")]
    [InlineData("fact-id")]
    void should_keep_the_generated_source_fingerprint(string change) =>
        _changed[change].Report!.Fingerprints.GeneratedSource.ShouldEqual(_original.Report!.Fingerprints.GeneratedSource);
}
