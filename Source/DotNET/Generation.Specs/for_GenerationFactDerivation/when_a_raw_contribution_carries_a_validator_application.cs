// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_GenerationFactDerivation;

public class when_a_raw_contribution_carries_a_validator_application : given.validator_facts
{
    GenerationDerivationSnapshot _result = null!;

    void Because() => _result = Derive(AdapterApplication(), Declaration(), Applicability(), EntryPoint(), Activation());

    [Fact] void should_ignore_it_for_derivation() => Applications(_result).Single().Fact.Id.Value
        .StartsWith(ValidatorApplicationDerivation.FactIdPrefix, StringComparison.Ordinal).ShouldBeTrue();
    [Fact] void should_report_GEN0103() => _result.Diagnostics.Single(diagnostic => diagnostic.Code == GenerationDiagnosticCodes.AdapterEmittedValidatorApplication).Source.ShouldEqual(AdapterApplication().Evidence.Source);
}
