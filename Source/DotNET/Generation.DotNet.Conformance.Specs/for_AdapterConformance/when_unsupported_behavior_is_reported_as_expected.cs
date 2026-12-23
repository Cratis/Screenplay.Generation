// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.Conformance.for_AdapterConformance;

public class when_unsupported_behavior_is_reported_as_expected : given.a_marker_fixture
{
    void Establish()
    {
        Adapter.ReportSeverity = GenerationDiagnosticSeverity.Warning;
        Fixture = Fixture with { ExpectedDiagnostics = [Unsupported] };
    }

    void Because() => Result = Run(Fixture);

    [Fact] void should_conform() => Result.IsConformant.ShouldBeTrue();
}
