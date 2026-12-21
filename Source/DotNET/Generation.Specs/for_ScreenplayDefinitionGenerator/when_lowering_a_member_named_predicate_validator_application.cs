// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator;

public class when_lowering_a_member_named_predicate_validator_application : given.validator_facts
{
    void Because() => Generate("number");

    [Fact] void should_emit_the_member_rule_in_the_command_validate_block() => Result.Source.ShouldContain($"number rule {Predicate}");
    [Fact] void should_mark_the_application_lowered() => Applications.Single().Disposition.ShouldEqual(GenerationFactDisposition.Lowered);
    [Fact] void should_compile_and_roundtrip() => Result.IsSuccess.ShouldBeTrue();
}
