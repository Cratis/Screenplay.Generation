// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.Conformance.for_AdapterConformance;

public class when_a_tolerant_adapter_reads_robustness_sources : given.a_marker_fixture
{
    void Establish() => Fixture = Fixture with { Projects = [AdapterConformanceProject.WithRobustnessSources(Fixture.Projects.Single())] };

    void Because() => Result = Run(Fixture);

    [Fact] void should_conform_without_changing_the_expected_model() => Result.IsConformant.ShouldBeTrue();
    [Fact] void should_compare_the_fixture() => Result.ComparedFixtures.ShouldEqual(1);
}
