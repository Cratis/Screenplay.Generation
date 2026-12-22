// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator;

public class when_validator_activation_varies_by_command_entry_point : given.validator_facts
{
    [Fact]
    void should_omit_the_rule_with_located_GEN0101_when_only_one_entry_point_validates()
    {
        Generate("number", multipleEntries: true);

        Rules.ShouldBeEmpty();
        Result.Diagnostics.Single(diagnostic => diagnostic.Code == GenerationDiagnosticCodes.UnsupportedValidatorApplicationRule).Source.ShouldNotBeNull();
        Applications.Single().Disposition.ShouldEqual(GenerationFactDisposition.OmittedWithDiagnostic);
    }

    [Fact]
    void should_emit_one_rule_when_every_entry_point_validates()
    {
        Generate("number", multipleEntries: true, activateBoth: true);

        Rules.Single().Property.ShouldEqual("number");
        Applications.Select(record => record.Disposition).ShouldEqual([GenerationFactDisposition.Lowered, GenerationFactDisposition.Lowered]);
    }
}
