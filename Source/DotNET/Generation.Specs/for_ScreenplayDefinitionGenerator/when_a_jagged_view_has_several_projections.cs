// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator;

public class when_a_jagged_view_has_several_projections : given.jagged_array_members
{
    GeneratedScreenplayDefinition[] _results = null!;
    GeneratedScreenplayDefinition[] _reversed = null!;

    void Because()
    {
        var facts = MemberFacts(true, ArrayOfArrays, projection: true);
        var projection = facts.OfType<TypeUseCompatibilityProjectionFact>().Single();
        facts = [.. facts, projection with { Id = new FactId { Value = "critter-stack:another-projection" } }];
        _results = GenerateBoth(facts);
        _reversed = GenerateBoth([.. facts.Reverse()]);
    }

    [Fact] void should_keep_the_graph_under_reversal() => _results.Select(result => AdapterRunProjection(result.Graph))
        .ShouldEqual(_reversed.Select(result => AdapterRunProjection(result.Graph)));
    [Fact] void should_list_each_participant_once_in_a_stable_order() => _results.Concat(_reversed)
        .SelectMany(result => result.Diagnostics.Where(diagnostic => diagnostic.Code == GenerationDiagnosticCodes.InvalidTypeUseCompatibilityProjection))
        .Select(diagnostic => string.Join(',', diagnostic.Facts.Select(id => id.Value)))
        .Distinct()
        .ShouldContainOnly("critter-stack:another-projection,critter-stack:projection,critter-stack:type-use");
}
