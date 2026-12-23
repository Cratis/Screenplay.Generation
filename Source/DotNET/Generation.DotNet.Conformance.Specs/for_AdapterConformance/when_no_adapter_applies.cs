// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.Conformance.for_AdapterConformance;

public class when_no_adapter_applies : given.a_marker_fixture
{
    void Establish() => Adapter = new(attribute: "AbsentAttribute");

    void Because() => Result = Run(Fixture);

    [Fact] void should_report_that_no_adapter_applied_to_the_fixture() =>
        Result.Failures.Single(failure => failure.Fixture == Fixture.Name).Kind.ShouldEqual(AdapterConformanceFailureKind.AdapterNotApplicable);

    [Fact] void should_not_compare_a_model() => Result.ComparedFixtures.ShouldEqual(0);
}
