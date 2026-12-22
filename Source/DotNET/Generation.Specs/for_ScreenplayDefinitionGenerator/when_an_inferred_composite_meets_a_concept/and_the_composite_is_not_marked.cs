// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator.when_an_inferred_composite_meets_a_concept;

public class and_the_composite_is_not_marked : given.a_composite_and_a_concept
{
    GeneratedScreenplayDefinition _result = null!;

    void Because() => _result = Generate([.. Owner(), Composite() with { YieldsToConcept = false }], ConceptFacts());

    [Theory]
    [InlineData(GenerationDiagnosticCodes.ConflictingCompositeTypeName)]
    [InlineData(GenerationDiagnosticCodes.ConflictingTypeUseTarget)]
    void should_keep_the_existing_error(string code) => _result.Diagnostics.Any(diagnostic => diagnostic.Code == code).ShouldBeTrue();
}
