// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_GenerationReportWriter;

public class when_a_generated_report_links_to_an_omission : given.a_report
{
    ArgumentException? _exception;

    void Because()
    {
        var report = WithMeaning(Concept()) with { Omissions = [new() { Declaration = "policy:Managers", Kind = "policy" }] };
        _exception = Catch.Exception<ArgumentException>(() => GenerationReportWriter.Write(report with
        {
            Facts = [report.Facts[0], report.Facts[1] with { Omission = "policy:Managers" }]
        }));
    }

    [Fact] void should_refuse_the_member_its_schema_does_not_have() => _exception!.Message.ShouldContain(GenerationDiagnosticCodes.UnclassifiedReportValue);
}
