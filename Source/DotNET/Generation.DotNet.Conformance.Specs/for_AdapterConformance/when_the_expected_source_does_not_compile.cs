// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.Conformance.for_AdapterConformance;

public class when_the_expected_source_does_not_compile : given.a_marker_fixture
{
    void Establish() => Fixture = Fixture with { ExpectedScreenplay = "not Screenplay" };

    void Because() => Result = Run(Fixture);

    [Fact] void should_report_an_invalid_fixture() => Result.Failures.Single().Kind.ShouldEqual(AdapterConformanceFailureKind.InvalidFixture);
    [Fact] void should_not_compare_an_invalid_model() => Result.ComparedFixtures.ShouldEqual(0);
    [Fact] void should_not_run_adapters_against_an_invalid_fixture() => Adapter.ProbeCount.ShouldEqual(0);
}
