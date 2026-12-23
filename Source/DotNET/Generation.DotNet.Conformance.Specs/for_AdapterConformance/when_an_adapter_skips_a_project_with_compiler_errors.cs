// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.Conformance.for_AdapterConformance;

public class when_an_adapter_skips_a_project_with_compiler_errors : given.a_marker_fixture
{
    void Establish()
    {
        Fixture = Fixture with { Projects = [AdapterConformanceProject.WithRobustnessSources(Fixture.Projects.Single())] };
        Adapter.SkipWhen = project => project.Compilation.GetDiagnostics().Any(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
    }

    void Because() => Result = Run(Fixture);

    [Fact] void should_report_that_the_recognized_model_changed() =>
        Result.Failures.Any(failure => failure.Kind == AdapterConformanceFailureKind.ModelDifference).ShouldBeTrue();

    [Fact] void should_compare_the_model() => Result.ComparedFixtures.ShouldEqual(1);
}
