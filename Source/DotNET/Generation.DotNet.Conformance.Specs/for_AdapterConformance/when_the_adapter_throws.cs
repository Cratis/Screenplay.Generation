// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.Conformance.for_AdapterConformance;

public class when_the_adapter_throws : given.a_marker_fixture
{
    AdapterConformanceFixture _failingFixture = null!;

    void Establish()
    {
        _failingFixture = Fixture with { Name = "Throwing", Projects = [Fixture.Projects[0] with { Name = "Throwing" }] };
        Adapter.ThrowWhen = project => project.Name == "Throwing";
    }

    void Because() => Result = Run(_failingFixture, Fixture);

    [Fact] void should_report_the_failed_execution() => Result.Failures.Single().Kind.ShouldEqual(AdapterConformanceFailureKind.AdapterFailed);
    [Fact] void should_identify_the_failed_fixture() => Result.Failures.Single().Fixture.ShouldEqual(_failingFixture.Name);
    [Fact] void should_report_the_runner_diagnostic() => Result.Report.ShouldContain(DotNetAdapterGenerationDiagnosticCodes.OperationFailed);
    [Fact] void should_compare_the_later_fixture() => Result.ComparedFixtures.ShouldEqual(1);
}
