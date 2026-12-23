// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.Conformance.for_AdapterConformance;

public class when_fixture_names_repeat : given.a_marker_fixture
{
    void Because() => Result = Run(Fixture, Fixture);

    [Fact] void should_reject_both_fixtures() => Result.Failures.Select(failure => failure.Kind).ShouldEqual(
        [AdapterConformanceFailureKind.InvalidFixture, AdapterConformanceFailureKind.InvalidFixture]);

    [Fact] void should_not_compare_the_repeated_fixtures() => Result.ComparedFixtures.ShouldEqual(0);
}
