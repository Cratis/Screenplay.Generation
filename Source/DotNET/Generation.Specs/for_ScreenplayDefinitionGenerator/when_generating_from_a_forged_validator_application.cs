// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator;

public class when_generating_from_a_forged_validator_application : given.validator_facts
{
    [Fact]
    void should_report_GEN0103_without_lowering_the_forged_rule()
    {
        GenerateWithForgedApplication();

        Result.Diagnostics.Single(diagnostic => diagnostic.Code == GenerationDiagnosticCodes.AdapterEmittedValidatorApplication).Source.ShouldNotBeNull();
        Rules.ShouldBeEmpty();
    }
}
