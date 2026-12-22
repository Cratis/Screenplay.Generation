// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_GenerationReport;

public class when_projecting_a_unicode_concept_name : given.a_report_fixture
{
    GenerationReportResult _result = null!;

    void Because() => _result = Report(WithFacts(Concept("Åpningstid", GenerationPrimitiveKind.Text).Facts));

    [Fact] void should_not_refuse_the_report() => _result.Refusals.ShouldBeEmpty();
    [Fact] void should_report_the_concept() => _result.Report!.Meaning.Select(entry => entry.Id).ShouldContainOnly("concept:Åpningstid");
}
