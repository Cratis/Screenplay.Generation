// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator;

public class when_specification_event_sources_are_not_allowed : given.a_specification_fixture
{
    static readonly SpecificationEventSource _text = new() { Kind = SpecificationValueKind.Text, Scalar = "acct-1" };
    GeneratedScreenplayDefinition _result = null!;

    void Because()
    {
        StepSpec when = new(SpecificationStepPhase.When, SpecificationStepKind.Command, _command);
        StepSpec then = new(SpecificationStepPhase.Then, SpecificationStepKind.Event, _event);
        List<GenerationFact> facts =
        [
            .. IdentifiedArtifacts(),
            .. Scenario("E00", _command, [when, new(SpecificationStepPhase.Then, SpecificationStepKind.Event, _event, EventSource: _text)]),
            .. Scenario("E01", _command, [when, new(SpecificationStepPhase.Then, SpecificationStepKind.Error, null, EventSource: _text)]),
            .. Scenario("E02", _command, [new(SpecificationStepPhase.Given, SpecificationStepKind.ReadModel, _readModel, EventSource: _text), when, then]),
            .. Scenario("E03", _query, [new(SpecificationStepPhase.Then, SpecificationStepKind.Read, _query, EventSource: _text)]),
            .. Scenario("E04", _command, [when, new(SpecificationStepPhase.Then, SpecificationStepKind.ReadModel, _readModel, EventSource: _text)]),
            .. Scenario("E05", _command, [new(SpecificationStepPhase.When, SpecificationStepKind.Command, _command, EventSource: new() { Kind = SpecificationValueKind.Number, Scalar = "x" }), then]),
            .. Scenario("E06", _command, [new(SpecificationStepPhase.When, SpecificationStepKind.Command, _command, EventSource: new() { Kind = SpecificationValueKind.Boolean, Scalar = "yes" }), then]),
            .. Scenario("E07", _command, [new(SpecificationStepPhase.When, SpecificationStepKind.Command, _command, EventSource: new() { Kind = SpecificationValueKind.Text, Scalar = null! }), then])
        ];

        _result = Generator.Generate(Snapshot(Completed(Adapter, [.. facts])), new ScreenplayGenerationOptions { Domain = "Banking" });
    }

    [Fact] void should_report_every_invalid_source_as_unsupported() => Rejected().ShouldEqual(
        "E01", "E02", "E03", "E04", "E05", "E06", "E07");

    [Fact] void should_locate_every_diagnostic() => _result.Diagnostics
        .Where(_ => _.Code == GenerationDiagnosticCodes.UnsupportedSpecificationEventSource)
        .All(_ => _.Source is not null).ShouldBeTrue();

    [Fact] void should_still_lower_the_valid_scenario() => _result.Source.ShouldContain("for \"acct-1\"");

    string[] Rejected() =>
    [
        .. _result.Diagnostics
            .Where(_ => _.Code == GenerationDiagnosticCodes.UnsupportedSpecificationEventSource)
            .Select(_ => _.Subject!.Value.Replace("dotnet://Banking/Specs.", string.Empty, StringComparison.Ordinal))
            .Order(StringComparer.Ordinal)
    ];
}
