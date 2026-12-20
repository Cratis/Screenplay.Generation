// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator;

public class when_specification_event_sources_are_not_scalar : given.a_specification_fixture
{
    GeneratedScreenplayDefinition _result = null!;

    void Because()
    {
        StepSpec then = new(SpecificationStepPhase.Then, SpecificationStepKind.Event, _event);
        List<GenerationFact> facts =
        [
            .. IdentifiedArtifacts(),
            .. Scenario("N01", _command, [Command(SpecificationValueKind.Null), then]),
            .. Scenario("N02", _command, [Command(SpecificationValueKind.Collection), then]),
            .. Scenario("N03", _command, [Command(SpecificationValueKind.Composite), then]),
            .. Scenario("N04", _command, [Command(SpecificationValueKind.Unknown), then])
        ];

        _result = Generator.Generate(Snapshot(Completed(Adapter, [.. facts])), new ScreenplayGenerationOptions { Domain = "Banking" });
    }

    [Fact] void should_report_every_non_scalar_source_as_unsupported() => _result.Diagnostics
        .Count(_ => _.Code == GenerationDiagnosticCodes.UnsupportedSpecificationEventSource).ShouldEqual(4);

    [Fact] void should_not_emit_any_scenario() => _result.Source.ShouldNotContain("specification");

    StepSpec Command(SpecificationValueKind kind) =>
        new(SpecificationStepPhase.When, SpecificationStepKind.Command, _command, EventSource: new() { Kind = kind, Scalar = "x" });
}
