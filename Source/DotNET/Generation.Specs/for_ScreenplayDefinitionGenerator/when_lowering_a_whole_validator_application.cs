// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator;

public class when_lowering_a_whole_validator_application : given.validator_facts
{
    void Because() => Generate(null);

    [Fact] void should_omit_the_rule() => Rules.ShouldBeEmpty();
    [Fact] void should_report_located_GEN0101() => Result.Diagnostics.Single(diagnostic => diagnostic.Code == GenerationDiagnosticCodes.UnsupportedValidatorApplicationRule).Source.ShouldNotBeNull();
    [Fact] void should_record_omitted_with_diagnostic() => Applications.Single().Disposition.ShouldEqual(GenerationFactDisposition.OmittedWithDiagnostic);
}
