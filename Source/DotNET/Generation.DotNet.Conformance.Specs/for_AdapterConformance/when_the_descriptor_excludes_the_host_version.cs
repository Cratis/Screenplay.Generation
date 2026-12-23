// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.Conformance.for_AdapterConformance;

public class when_the_descriptor_excludes_the_host_version : given.a_marker_fixture
{
    void Establish() => Adapter = new()
    {
        Descriptor = Adapter.Descriptor with
        {
            CompatibleGenerationVersions = new() { MinimumInclusive = new Version(2, 0) }
        }
    };

    void Because() => Result = AdapterConformance.Run([DotNetAdapterRegistration.For(Adapter)], [Fixture], new Version(1, 0));

    [Fact] void should_report_refusal() => Result.Failures.Single().Kind.ShouldEqual(AdapterConformanceFailureKind.AdapterRefused);
    [Fact] void should_report_the_compatibility_diagnostic() => Result.Report.ShouldContain(DotNetAdapterGenerationDiagnosticCodes.IncompatibleGenerationVersion);
    [Fact] void should_not_probe_the_adapter() => Adapter.ProbeCount.ShouldEqual(0);
}
