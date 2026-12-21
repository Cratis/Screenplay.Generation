// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator;

public class when_a_validator_rule_cannot_be_represented : given.validator_facts
{
    [Theory]
    [InlineData("missing", Predicate, null, ValidatorRuleKind.NamedPredicate)]
    [InlineData("number", "not.a.name", null, ValidatorRuleKind.NamedPredicate)]
    [InlineData("number", Predicate, "../Validator.cs", ValidatorRuleKind.NamedPredicate)]
    [InlineData("number", Predicate, null, ValidatorRuleKind.Unknown)]
    void should_omit_the_rule_with_located_GEN0101(string member, string predicate, string? file, ValidatorRuleKind kind)
    {
        Generate(member, predicate: predicate, file: file, kind: kind);

        Rules.ShouldBeEmpty();
        Result.Diagnostics.Single(diagnostic => diagnostic.Code == GenerationDiagnosticCodes.UnsupportedValidatorApplicationRule).Source.ShouldNotBeNull();
    }
}
