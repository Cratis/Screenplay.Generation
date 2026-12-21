// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator;

public class when_generating_without_validator_facts : given.a_generator
{
    const string Golden = """
        domain Banking

        concept AccountNumber : String
          file Concepts/AccountNumber.cs
          validate
            rule BeValidAccountNumber message "Must be a valid account number"
              file Concepts/Validation/BeValidAccountNumber.cs
        """ + "\n";

    GeneratedScreenplayDefinition _result = null!;

    void Because()
    {
        var concept = Concept("AccountNumber", GenerationPrimitiveKind.Text);
        var rule = Validation("account-number-format", concept.Subject, "format", "BeValidAccountNumber", "Must be a valid account number", "Concepts\\Validation\\BeValidAccountNumber.cs");
        _result = Generator.Generate(Snapshot(Completed(Adapter, [.. concept.Facts, rule])), new ScreenplayGenerationOptions { Domain = "Banking" });
    }

    [Fact] void should_preserve_the_exact_concept_validation_source() => _result.Source.ShouldEqual(Golden);
    [Fact] void should_preserve_the_derivation_rule_keys() => _result.AdapterRun.Derivation.Rules.Select(record => record.Rule.Id).ShouldEqual(["cratis.screenplay.type-use-binding"]);
    [Fact] void should_not_register_validator_application_derivation() => _result.AdapterRun.Derivation.Rules.Select(record => record.Rule.Id).ShouldNotContain("cratis.screenplay.validator-applications");
}
