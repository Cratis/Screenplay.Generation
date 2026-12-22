// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_GenerationReportWriter;

public class when_writing_a_report_with_a_forged_content_suffix : for_GenerationReport.given.a_colliding_fixture
{
    GenerationReport _report = null!;
    Exception _exception = null!;

    void Establish()
    {
        var result = Report(WithFacts(Colliding()));
        var id = Links(result)["artifact:AllAccounts"]!;
        var forged = id[..(id.IndexOf('~') + 1)] + new string('0', 64);
        _report = result.Report! with
        {
            Meaning = [.. result.Report.Meaning.Select(entry => entry.Id == id ? entry with { Id = forged } : entry)],
            Facts = [.. result.Report.Facts.Select(fact => fact.Meaning == id ? fact with { Meaning = forged } : fact)]
        };
    }

    void Because() => _exception = Catch.Exception<ArgumentException>(() => GenerationReportWriter.Write(_report));

    [Fact] void should_refuse_the_suffix() => _exception.Message.ShouldContain(GenerationDiagnosticCodes.UnsafeReportValue);
}
