// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.Conformance.for_AdapterConformance;

public class when_unsupported_behavior_is_omitted_silently : given.a_marker_fixture
{
    void Establish() => Fixture = Fixture with { ExpectedDiagnostics = [Unsupported] };

    void Because() => Result = Run(Fixture);

    [Fact] void should_report_the_missing_diagnostic() => Result.Failures.Single().Kind.ShouldEqual(AdapterConformanceFailureKind.MissingDiagnostic);
    [Fact] void should_identify_the_code() => Result.Report.ShouldContain(Unsupported);
    [Fact] void should_still_compare_the_model() => Result.ComparedFixtures.ShouldEqual(1);
}
