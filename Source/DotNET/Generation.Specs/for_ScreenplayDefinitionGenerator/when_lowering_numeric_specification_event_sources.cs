// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator;

public class when_lowering_numeric_specification_event_sources : given.a_specification_fixture
{
    GeneratedScreenplayDefinition _result = null!;

    void Because() => _result = Generator.Generate(
        Snapshot(Completed(Adapter, [.. IdentifiedArtifacts("Int"), .. Scenario(
            "N01",
            _command,
            [
                new(SpecificationStepPhase.When, SpecificationStepKind.Command, _command, EventSource: new() { Kind = SpecificationValueKind.Number, Scalar = "42.0" }),
                new(SpecificationStepPhase.Then, SpecificationStepKind.Event, _event, EventSource: new() { Kind = SpecificationValueKind.Number, Scalar = "42" })
            ])])),
        new ScreenplayGenerationOptions { Domain = "Banking" });

    [Fact] void should_succeed() => _result.IsSuccess.ShouldBeTrue();
    [Fact] void should_lower_the_canonical_literal() => _result.Source.ShouldContain("for 42");
    [Fact] void should_not_keep_the_written_fraction() => _result.Source.ShouldNotContain("42.0");
    [Fact] void should_bind_semantically() => Binds(_result.Source).ShouldBeTrue();
}
