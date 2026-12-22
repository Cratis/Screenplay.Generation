// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator;

public class when_a_mixed_slice_spans_the_default_feature : given.mixed_slice_generation
{
    GeneratedScreenplayDefinition _result = null!;

    void Establish()
    {
        Write = InFeatures(Write);
        Read = InFeatures(Read, "General");
    }

    void Because() => _result = Generator.Generate([Contribution(Write), new AdapterContribution { Adapter = OtherAdapter, Facts = Read }], Options);

    [Fact] void should_generate_a_valid_definition() => _result.IsSuccess.ShouldBeTrue();
    [Fact] void should_place_the_command_in_its_own_slice() => _result.Source.ShouldContain("slice StateChange Write");
    [Fact] void should_place_the_read_model_in_its_own_slice() => _result.Source.ShouldContain("slice StateView View");

    static GenerationFact[] InFeatures(GenerationFact[] facts, params string[] features) =>
        [.. facts.Select(fact => fact is ArtifactPlacementFact placement ? placement with { Placement = placement.Placement with { Features = features } } : fact)];
}
