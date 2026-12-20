// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator.when_lowering_composite_declarations;

public class and_inputs_are_permuted : given.composite_declarations
{
    GeneratedScreenplayDefinition _forward;
    GeneratedScreenplayDefinition _reverse;

    void Because()
    {
        var facts = NestedTypes();
        var options = new ScreenplayGenerationOptions { Domain = "Incidents" };
        _forward = Generator.Generate([Contribution(facts[..2]), Contribution(facts[2..])], options);
        _reverse = Generator.Generate([Contribution([.. facts[2..].Reverse()]), Contribution([.. facts[..2].Reverse()])], options);
    }

    [Fact] void should_generate_identical_source() => _reverse.Source.ShouldEqual(_forward.Source);
    [Fact] void should_report_identical_diagnostics() => JsonSerializer.Serialize(_reverse.Diagnostics).ShouldEqual(JsonSerializer.Serialize(_forward.Diagnostics));
}
