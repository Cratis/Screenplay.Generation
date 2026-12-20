// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_GenerationFactDerivation;

public class when_two_producers_declare_the_same_rule : given.validator_facts
{
    GenerationFactRecord _application = null!;
    GenerationFact[] _inputs = null!;

    void Because()
    {
        _inputs = [Declaration(), Declaration(ConceptAdapter), Applicability(), EntryPoint(), Activation()];
        _application = Applications(Derive(_inputs)).Single();
    }

    [Fact] void should_corroborate_into_one_rule() => ((ValidatorApplicationFact)_application.Fact).Definition.RuleIdentities.ShouldContainOnly("customer-code");
    [Fact] void should_include_both_producers_in_lineage() => _application.Lineage!.Inputs.ShouldContainOnly([.. _inputs.Select(fact => fact.Id)]);
    [Fact] void should_merge_evidence() => _application.Lineage!.Evidence.ShouldContainOnly([.. _inputs.Select(fact => fact.Evidence)]);
}
