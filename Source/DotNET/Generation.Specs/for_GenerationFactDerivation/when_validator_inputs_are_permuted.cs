// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_GenerationFactDerivation;

public class when_validator_inputs_are_permuted : given.validator_facts
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    void should_produce_recursively_identical_facts_lineage_and_diagnostics(bool conflict)
    {
        var declaration = Declaration();
        var extraRule = declaration.Definition.Rules[0] with { RuleIdentity = "extra", Predicate = "BeRecognized" };
        var activation = Activation(null, "fluentvalidation", "public", "internal");
        var corroborating = Declaration(ConceptAdapter, conflict ? "BeDifferent" : "BeValidCode");
        var forward = Derive(
            declaration with { Definition = declaration.Definition with { Rules = [.. declaration.Definition.Rules, extraRule] } },
            corroborating,
            Applicability(),
            EntryPoint(),
            activation);
        var reverse = Derive(
            activation with { Definition = activation.Definition with { Visibilities = ["internal", "public"] } },
            EntryPoint(),
            Applicability(),
            corroborating,
            declaration with { Definition = declaration.Definition with { Rules = [extraRule, .. declaration.Definition.Rules] } });

        Projection(reverse).ShouldEqual(Projection(forward));
    }
}
