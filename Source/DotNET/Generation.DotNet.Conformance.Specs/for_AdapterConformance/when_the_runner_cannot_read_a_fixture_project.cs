// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.Conformance.for_AdapterConformance;

public class when_the_runner_cannot_read_a_fixture_project : given.a_marker_fixture
{
    void Because() => Result = Run(Fixture with { Name = "Invalid project", Projects = [null!] }, Fixture);

    [Fact]
    void should_report_a_fixture_failure() => Result.Failures.Single().Kind.ShouldEqual(AdapterConformanceFailureKind.AdapterFailed);

    [Fact]
    void should_still_compare_the_next_fixture() => Result.ComparedFixtures.ShouldEqual(1);
}
