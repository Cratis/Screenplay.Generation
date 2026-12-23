// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.Conformance.for_AdapterConformance;

public class when_there_are_no_fixtures : given.a_marker_fixture
{
    void Because() => Result = Run();

    [Fact] void should_not_conform() => Result.IsConformant.ShouldBeFalse();
    [Fact] void should_report_the_run_failure() => Result.Failures.Single().Kind.ShouldEqual(AdapterConformanceFailureKind.NoFixtures);
    [Fact] void should_not_attach_the_failure_to_a_fixture() => Result.Failures.Single().Fixture.ShouldBeNull();
}
