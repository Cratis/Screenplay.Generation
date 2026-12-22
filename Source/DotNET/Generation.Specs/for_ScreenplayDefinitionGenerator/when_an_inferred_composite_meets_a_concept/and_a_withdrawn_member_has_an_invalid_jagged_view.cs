// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator.when_an_inferred_composite_meets_a_concept;

public class and_a_withdrawn_member_has_an_invalid_jagged_view : given.a_composite_and_a_concept
{
    GeneratedScreenplayDefinition _result = null!;

    void Because()
    {
        var composite = Composite();
        var (field, use) = Field(composite, "jagged", "Int");
        var invalid = use with { Definition = use.Definition with { UseLegacyJaggedArrayReference = true } };
        _result = Generate([.. Owner(), composite, field, invalid], ConceptFacts());
    }

    [Fact] void should_not_report_a_jagged_view_error() => _result.Diagnostics.Any(diagnostic =>
        diagnostic.Code == GenerationDiagnosticCodes.InvalidTypeUseCompatibilityProjection).ShouldBeFalse();
    [Fact] void should_succeed() => _result.IsSuccess.ShouldBeTrue();
}
