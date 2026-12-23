// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.Conformance.for_AdapterConformance;

public class when_an_unexpected_warning_is_reported : given.a_marker_fixture
{
    void Establish() => Adapter.ReportSeverity = GenerationDiagnosticSeverity.Warning;

    void Because() => Result = Run(Fixture);

    [Fact] void should_report_the_unexpected_diagnostic_once() => Result.Failures.Single().Kind.ShouldEqual(AdapterConformanceFailureKind.UnexpectedDiagnostic);
    [Fact] void should_identify_the_code() => Result.Report.ShouldContain(Unsupported);
}
