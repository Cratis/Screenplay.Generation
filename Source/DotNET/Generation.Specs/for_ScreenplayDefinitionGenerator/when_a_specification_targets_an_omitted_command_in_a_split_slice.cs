// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator;

public class when_a_specification_targets_an_omitted_command_in_a_split_slice : given.a_specification_fixture
{
    GeneratedScreenplayDefinition _result = null!;
    GeneratedScreenplayDefinition _reversed = null!;

    void Because() => (_result, _reversed) = GenerateWithFallbacks("Write", "View", "Write");

    [Fact] void should_write_the_scenario_in_the_events_slice() => _result.Application.Modules.Single().Features.Single().Slices
        .Single(slice => slice.Name == "Write").Specifications.Select(specification => specification.Name).ShouldEqual(["ScenarioReplay"]);
    [Fact] void should_generate_successfully_without_the_command() => _result.IsSuccess.ShouldBeTrue();
    [Fact] void should_report_the_missing_concept_on_the_command() => _result.Diagnostics.Any(diagnostic => diagnostic.Code == GenerationDiagnosticCodes.MissingConceptReference && diagnostic.Subject == SubjectOf("Amount")).ShouldBeTrue();
    [Fact] void should_keep_source_regardless_of_adapter_order() => _reversed.Source.ShouldEqual(_result.Source);

    [Theory]
    [InlineData(null)]
    [InlineData("Shared")]
    void should_write_the_scenario_in_the_suffixed_events_slice(string? fallback)
    {
        var (forward, reversed) = GenerateWithFallbacks(fallback, null, "Other");

        forward.Application.Modules.Single().Features.Single().Slices.Single(slice => slice.Name == "SharedStateChange")
            .Specifications.Select(specification => specification.Name).ShouldEqual(["ScenarioReplay"]);
        reversed.Source.ShouldEqual(forward.Source);
    }

    (GeneratedScreenplayDefinition Forward, GeneratedScreenplayDefinition Reversed) GenerateWithFallbacks(string? fallback, string? viewFallback, string retrySlice)
    {
        var amount = Artifact(ArtifactKind.Concept, "Amount", "Shared", GenerationSliceKind.StateChange, 1).OfType<ArtifactFact>().Single();
        var retry = Artifact(ArtifactKind.Command, "Retry", retrySlice, GenerationSliceKind.StateChange, 2);
        var write = Artifact(ArtifactKind.Command, "Write", "Shared", GenerationSliceKind.StateChange, 3, properties: [Property("total", "Amount", amount.Subject)]);
        var registered = Artifact(ArtifactKind.Event, "Registered", "Shared", GenerationSliceKind.StateChange, 4);
        var readAdapter = new AdapterIdentity { Id = "read-models", Version = "1.0.0" };
        var read = Artifact(ArtifactKind.ReadModel, "View", "Shared", GenerationSliceKind.StateView, 5)
            .Select(fact => fact with { Evidence = fact.Evidence with { Adapter = readAdapter } });
        var commandFacts = new AdapterContribution
        {
            Adapter = Adapter,
            Facts =
            [
                amount,
                .. retry,
                .. WithFallback(write, fallback),
                .. WithFallback(registered, fallback),
                Relation(RelationshipKind.Produces, "Write", "Registered"),
                Relation(RelationshipKind.Produces, "Retry", "Registered"),
                .. Scenario(
                    "Replay",
                    KeyOf(write),
                    [
                        new(SpecificationStepPhase.When, SpecificationStepKind.Command, KeyOf(retry)),
                        new(SpecificationStepPhase.Then, SpecificationStepKind.Event, KeyOf(registered))
                    ])
            ]
        };
        var readFacts = new AdapterContribution
        {
            Adapter = readAdapter,
            Facts = viewFallback is null ? [.. read] : [.. WithFallback(read, viewFallback)]
        };
        var options = new ScreenplayGenerationOptions { Domain = "Banking" };
        return (Generator.Generate([commandFacts, readFacts], options), Generator.Generate([readFacts, commandFacts], options));
    }

    static ArtifactKey KeyOf(IEnumerable<GenerationFact> facts) => facts.OfType<ArtifactFact>().Single().Definition.Key;

    static IEnumerable<GenerationFact> WithFallback(IEnumerable<GenerationFact> facts, string? slice) => facts.Select(fact =>
        fact is ArtifactPlacementFact placement ? placement with { MixedSliceFallback = new() { Slice = slice, Evidence = placement.Evidence } } : fact);
}
