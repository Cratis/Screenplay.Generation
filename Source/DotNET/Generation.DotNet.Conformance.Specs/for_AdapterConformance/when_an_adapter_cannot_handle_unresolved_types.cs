// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.Conformance.for_AdapterConformance;

public class when_an_adapter_cannot_handle_unresolved_types : given.a_marker_fixture
{
    void Establish()
    {
        Fixture = Fixture with { Projects = [AdapterConformanceProject.WithRobustnessSources(Fixture.Projects.Single())] };
        Adapter.ThrowWhen = project => project.Compilation.GetDiagnostics().Any(diagnostic => diagnostic.Id == "CS0246");
    }

    void Because() => Result = Run(Fixture);

    [Fact] void should_report_the_adapter_failure() => Result.Failures.Single().Kind.ShouldEqual(AdapterConformanceFailureKind.AdapterFailed);
}
