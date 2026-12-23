// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.Conformance.for_AdapterConformance;

public class when_the_generated_model_matches : given.a_marker_fixture
{
    void Because() => Result = Run(Fixture);

    [Fact] void should_conform() => Result.IsConformant.ShouldBeTrue();
    [Fact] void should_compare_the_fixture() => Result.ComparedFixtures.ShouldEqual(1);
}
