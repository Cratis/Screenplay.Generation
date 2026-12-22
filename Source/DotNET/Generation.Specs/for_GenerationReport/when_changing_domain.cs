// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_GenerationReport;

public class when_changing_domain : given.a_report_fixture
{
    GenerationReportResult _original = null!;
    GenerationReportResult _renamed = null!;

    void Because()
    {
        var snapshot = Realized();
        _original = Report(snapshot);
        _renamed = Generator.GenerateReport(snapshot, Options with { Domain = "Finance" }, new());
    }

    [Fact] void should_keep_the_semantic_fingerprint() => Semantic(_renamed).ShouldEqual(Semantic(_original));
    [Fact] void should_change_the_generated_source_fingerprint() => (_renamed.Report!.Fingerprints.GeneratedSource != _original.Report!.Fingerprints.GeneratedSource).ShouldBeTrue();
}
