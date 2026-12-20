// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_GenerationFactDerivation;

public class when_declarations_conflict_on_a_rule_identity : given.validator_facts
{
    GenerationDerivationSnapshot _result = null!;

    void Because() => _result = Derive(Declaration(), Declaration(ConceptAdapter, "BeDifferent"), Applicability(), EntryPoint(), Activation());

    [Fact] void should_report_the_located_conflict() => Conflict().Source.ShouldNotBeNull();
    [Fact] void should_identify_the_conflicting_declarations() => Conflict().Facts.ShouldContainOnly(Declaration().Id, Declaration(ConceptAdapter).Id);
    [Fact] void should_be_conflicted() => Conflict().Outcome.ShouldEqual(GenerationDiagnosticOutcome.Conflict);
    [Fact] void should_not_derive_an_application() => Applications(_result).ShouldBeEmpty();

    GenerationDiagnostic Conflict() => _result.Diagnostics.Single(diagnostic => diagnostic.Code == GenerationDiagnosticCodes.ConflictingValidatorRule);
}
