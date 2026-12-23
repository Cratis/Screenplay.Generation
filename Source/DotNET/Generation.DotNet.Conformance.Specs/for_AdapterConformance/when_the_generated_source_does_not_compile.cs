// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.Conformance.for_AdapterConformance;

public class when_the_generated_source_does_not_compile : given.a_marker_fixture
{
    void Establish() => Fixture = Fixture with { Domain = "!" };

    void Because() => Result = Run(Fixture);

    [Fact] void should_report_the_invalid_generated_model() =>
        Result.Failures.Single(failure => failure.Kind == AdapterConformanceFailureKind.InvalidGeneratedModel).Fixture.ShouldEqual(Fixture.Name);

    [Fact] void should_not_count_the_fixture_as_compared() => Result.ComparedFixtures.ShouldEqual(0);
}
