// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_GenerationResolver;

public class when_refusing_unsupported_v6_semantics : given.specification_facts
{
    // The step-kind contract has no clock, trigger, capture, controlled-occurrence or reaction kind.
    // An adapter can only carry such a step as an undefined kind, so every value must refuse the whole scenario.
    static readonly int[] _undefinedKinds = [5, 6, 7, 99];

    ResolvedApplicationGraph[] _results = [];

    void Because() => _results =
    [
        .. _undefinedKinds.Select(kind => new GenerationResolver().Resolve(
        [
            Contribution(
                FirstAdapter,
                CommandArtifact(),
                EventArtifact(),
                CommandPlacement(),
                EventPlacement(),
                Scenario(StepKey(0), StepKey(1)),
                Step(0, SpecificationStepPhase.When, (SpecificationStepKind)kind, CommandKey()),
                Step(1, SpecificationStepPhase.Then, SpecificationStepKind.Event, EventKey()))
        ]))
    ];

    [Fact] void should_admit_no_partial_scenario() => _results.All(result => result.Specifications.Count == 0).ShouldBeTrue();
    [Fact] void should_not_retain_the_undefined_step() => _results.All(result => result.SpecificationSteps.Count == 1).ShouldBeTrue();
    [Fact] void should_report_the_undefined_step_kind() => _results.All(result => result.Diagnostics.Any(diagnostic => diagnostic.Code == GenerationDiagnosticCodes.UnsupportedSpecificationStepKind)).ShouldBeTrue();
    [Fact] void should_refuse_the_whole_scenario() => _results.All(result => result.Diagnostics.Any(diagnostic => diagnostic.Code == GenerationDiagnosticCodes.IncompleteSpecificationScenario)).ShouldBeTrue();
    [Fact] void should_locate_the_refusal() => _results.All(result => result.Diagnostics.Single(diagnostic => diagnostic.Code == GenerationDiagnosticCodes.IncompleteSpecificationScenario).Source is not null).ShouldBeTrue();
}
