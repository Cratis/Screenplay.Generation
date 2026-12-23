// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.Conformance.for_AdapterConformance;

public class when_only_formatting_and_order_of_the_expected_source_differ : given.a_marker_fixture
{
    void Establish() => Fixture = Fixture with
    {
        ExpectedScreenplay = """
            domain Banking

            concept CustomerNumber : String
              file Concepts.cs


            concept AccountNumber : String
              file Concepts.cs
            """
    };

    void Because() => Result = Run(Fixture);

    [Fact] void should_conform() => Result.IsConformant.ShouldBeTrue();
}
