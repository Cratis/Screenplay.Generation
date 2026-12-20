// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator.when_lowering_composite_declarations;

public class and_a_field_uses_time_only : given.composite_declarations
{
    GeneratedScreenplayDefinition _result;

    void Because()
    {
        var contribution = Contribution(Event("Stop", "Travel", Property("time", "TimeOnly"))) with
        {
            Diagnostics =
            [
                new GenerationDiagnostic
                {
                    Code = "DOTNETFT0001",
                    Severity = GenerationDiagnosticSeverity.Warning,
                    Outcome = GenerationDiagnosticOutcome.Unsupported,
                    Message = "System.TimeOnly is unsupported"
                }
            ]
        };
        _result = Generator.Generate([contribution], new ScreenplayGenerationOptions { Domain = "Incidents" });
    }

    [Fact] void should_keep_the_time_only_name() => _result.Source.ShouldContain("time TimeOnly");
    [Theory]
    [InlineData("String")]
    [InlineData("DateTime")]
    void should_not_substitute_another_type(string type) => _result.Source.Contains($"time {type}", StringComparison.Ordinal).ShouldBeFalse();
    [Theory]
    [InlineData("type")]
    [InlineData("concept")]
    void should_not_declare_a_time_only_type_or_concept(string kind) => _result.Source.Contains($"{kind} TimeOnly", StringComparison.Ordinal).ShouldBeFalse();
    [Fact] void should_carry_the_unsupported_type_diagnostic() => _result.Diagnostics.Select(_ => _.Code).ShouldContain("DOTNETFT0001");
}
