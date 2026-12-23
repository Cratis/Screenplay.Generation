// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.Conformance.for_AdapterConformance;

public class when_the_report_only_domain_is_replaced : given.a_marker_fixture
{
    void Establish() => Fixture = Fixture with
    {
        ExpectedScreenplay = Expected.Replace("domain Banking", "domain Savings", StringComparison.Ordinal)
    };

    void Because() => Result = Run(Fixture);

    [Fact]
    void should_report_a_model_difference_for_each_domain() =>
        Result.Failures.Count(failure => failure.Kind == AdapterConformanceFailureKind.ModelDifference).ShouldEqual(2);
}
