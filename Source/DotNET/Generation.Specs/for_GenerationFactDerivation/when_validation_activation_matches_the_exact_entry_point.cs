// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_GenerationFactDerivation;

public class when_validation_activation_matches_the_exact_entry_point : given.validator_facts
{
    GenerationDerivationSnapshot _result = null!;
    GenerationFact[] _inputs = null!;

    void Because()
    {
        _inputs = [Declaration(), Applicability(), EntryPoint(), Activation()];
        _result = Derive(_inputs);
    }

    [Fact] void should_derive_one_application() => ((ValidatorApplicationFact)Applications(_result).Single().Fact).Definition.EntryPoint.ShouldEqual(Method);
    [Fact] void should_record_complete_input_lineage() => Applications(_result).Single().Lineage!.Inputs.ShouldContainOnly([.. _inputs.Select(fact => fact.Id)]);
}
