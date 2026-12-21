// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_GenerationFactDerivation;

public class when_validation_is_not_active_for_the_entry_point : given.validator_facts
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    void should_not_derive_an_application_or_report_a_validator_diagnostic(bool activates_another_method)
    {
        GenerationFact[] facts = [Declaration(), Applicability(), EntryPoint()];
        var result = Derive(activates_another_method ? [.. facts, Activation(OtherMethod)] : facts);

        Applications(result).ShouldBeEmpty();
        result.Diagnostics.ShouldBeEmpty();
    }
}
