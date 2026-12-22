// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator.when_an_inferred_composite_meets_a_concept;

public class and_the_concept_only_matches_its_own_uses : given.a_composite_and_a_concept
{
    GeneratedScreenplayDefinition _result = null!;

    void Because() => _result = Generate([.. Owner(), Composite()], ConceptFacts(yieldsName: true));

    [Fact] void should_keep_the_concept() => Member(_result).Type.TargetArtifactKind.ShouldEqual(ArtifactKind.Concept);
    [Fact] void should_not_report_a_name_yield() => _result.Diagnostics.Any(IsWarning).ShouldBeFalse();
}
