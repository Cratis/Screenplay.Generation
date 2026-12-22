// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator.when_an_inferred_composite_meets_a_concept;

public class and_names_match_but_subjects_differ : given.a_composite_and_a_concept
{
    GeneratedScreenplayDefinition _result = null!;

    void Because() => _result = Generate([.. Owner(), Composite()], Candidate("distinct", false, primitive: true, producer: Other));

    [Fact] void should_report_a_composite_name_conflict() => _result.Diagnostics.Count(diagnostic =>
        diagnostic.Code == GenerationDiagnosticCodes.ConflictingCompositeTypeName).ShouldEqual(1);
}
