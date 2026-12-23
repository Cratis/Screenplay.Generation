// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.Conformance.for_AdapterConformance;

public class when_one_adapter_is_never_exercised : given.a_marker_fixture
{
    MarkerAdapter _unused = null!;

    void Establish() => _unused = new("unused", "AbsentAttribute");

    void Because() => Result = AdapterConformance.Run(
        [DotNetAdapterRegistration.For(Adapter), DotNetAdapterRegistration.For(_unused)],
        [Fixture]);

    [Fact] void should_compare_the_matching_fixture() => Result.ComparedFixtures.ShouldEqual(1);
    [Fact] void should_not_conform() => Result.IsConformant.ShouldBeFalse();
    [Fact] void should_report_the_unexercised_adapter() => Result.Failures.Single().Kind.ShouldEqual(AdapterConformanceFailureKind.AdapterNotApplicable);
    [Fact] void should_identify_the_unexercised_adapter() => Result.Report.ShouldContain(_unused.Descriptor.Identity.Id);
    [Fact] void should_report_a_run_failure_not_a_fixture_failure() => Result.Failures.Single().Fixture.ShouldBeNull();
}
