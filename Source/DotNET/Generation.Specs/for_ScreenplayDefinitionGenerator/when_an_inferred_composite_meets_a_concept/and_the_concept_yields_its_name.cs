// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator.when_an_inferred_composite_meets_a_concept;

public class and_the_concept_yields_its_name : given.a_composite_and_a_concept
{
    GeneratedScreenplayDefinition _result = null!;

    void Because() => _result = Generate(
        [.. Owner(), Composite(), .. Candidate("distinct", false, primitive: true)], ConceptFacts(yieldsName: true));

    [Fact] void should_report_the_concepts_yield_once() => _result.Diagnostics.Count(IsWarning).ShouldEqual(1);
    [Fact] void should_keep_the_authored_name() => Member(_result).Type.Name.ShouldEqual("Permissions");
    [Fact] void should_not_redirect_the_member_to_a_different_subject() => Member(_result).Type.Subject.ShouldBeNull();
    [Fact] void should_not_restore_the_composite() => CompositeNames(_result).ShouldBeEmpty();
}
