// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.Conformance.for_AdapterConformance;

public class when_the_generated_model_differs : given.a_marker_fixture
{
    void Establish() => Fixture = Fixture with
    {
        ExpectedScreenplay = Expected.Replace("AccountNumber : String", "AccountNumber : Int", StringComparison.Ordinal)
    };

    void Because() => Result = Run(Fixture);

    [Fact] void should_not_conform() => Result.IsConformant.ShouldBeFalse();
    [Fact] void should_compare_the_fixture() => Result.ComparedFixtures.ShouldEqual(1);
    [Fact] void should_report_a_model_difference() => Result.Failures.Single().Kind.ShouldEqual(AdapterConformanceFailureKind.ModelDifference);
    [Fact] void should_identify_the_fixture() => Result.Failures.Single().Fixture.ShouldEqual(Fixture.Name);
    [Fact] void should_show_the_concept_path() => Result.Report.ShouldContain("[AccountNumber]");
    [Fact] void should_show_the_expected_value() => Result.Report.ShouldContain("integer");
    [Fact] void should_show_the_actual_value() => Result.Report.ShouldContain("string");
}
