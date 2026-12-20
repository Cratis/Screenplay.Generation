// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator;

public class when_specification_event_sources_cannot_be_bound : given.a_specification_fixture
{
    GeneratedScreenplayDefinition _result = null!;

    void Because()
    {
        StepSpec then = new(SpecificationStepPhase.Then, SpecificationStepKind.Event, _event);
        List<GenerationFact> facts =
        [
            .. IdentifiedArtifacts("Int"),
            .. Scenario("B01", _command, [Command(SpecificationValueKind.Text, "acct-1"), then]),
            .. Scenario("B02", _command, [Command(SpecificationValueKind.Number, "1.5"), then]),
            .. Scenario("B03", _command, [Command(SpecificationValueKind.Number, "9007199254740993"), then]),
            .. Scenario("B04", _command, [Command(SpecificationValueKind.Number, "1E3"), then]),
            .. Scenario("B05", _command, [Command(SpecificationValueKind.Boolean, "true"), then]),
            .. Scenario("B06", _command, [Command(SpecificationValueKind.Number, "7"), then])
        ];
        GenerationFact[] undeclared = [.. BankingArtifacts(), .. Scenario("B07", _command, [Command(SpecificationValueKind.Number, "7"), then])];

        _result = Generator.Generate(Snapshot(Completed(Adapter, [.. facts])), new ScreenplayGenerationOptions { Domain = "Banking" });
        _undeclared = Generator.Generate(Snapshot(Completed(Adapter, [.. undeclared])), new ScreenplayGenerationOptions { Domain = "Banking" });
    }

    GeneratedScreenplayDefinition _undeclared = null!;

    [Fact] void should_reject_every_unbindable_source() => Rejected(_result).ShouldEqual("B01", "B02", "B03", "B04", "B05");
    [Fact] void should_reject_a_source_without_an_identifier() => Rejected(_undeclared).ShouldEqual("B07");
    [Fact] void should_still_lower_the_bindable_scenario() => _result.Source.ShouldContain("for 7");
    [Fact] void should_not_lower_a_precision_losing_number() => _result.Source.ShouldNotContain("9007199254740");
    [Fact] void should_agree_with_screenplay_that_a_source_needs_an_identifier() => Binds(
        "module M\n  feature F\n    slice StateChange S\n      command C\n        name String\n        produces E\n      event E\n        name String\n      specification X\n        when C\n          for 42\n").ShouldBeFalse();
    [Fact] void should_bind_the_remaining_document() => Binds(_result.Source).ShouldBeTrue();

    static string[] Rejected(GeneratedScreenplayDefinition result) =>
    [
        .. result.Diagnostics
            .Where(_ => _.Code == GenerationDiagnosticCodes.UnsupportedSpecificationEventSource)
            .Select(_ => _.Subject!.Value.Replace("dotnet://Banking/Specs.", string.Empty, StringComparison.Ordinal))
            .Order(StringComparer.Ordinal)
    ];

    static StepSpec Command(SpecificationValueKind kind, string scalar) =>
        new(SpecificationStepPhase.When, SpecificationStepKind.Command, new ArtifactKey { Subject = new SubjectId { Value = "dotnet://Banking/RegisterAccount" }, Kind = ArtifactKind.Command }, EventSource: new() { Kind = kind, Scalar = scalar });
}
