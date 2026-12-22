// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator;

public class when_lowering_numeric_specification_values : given.a_specification_fixture
{
    [Theory]
    [InlineData("42.0", "42")]
    [InlineData("1.50", "1.5")]
    [InlineData("+0042.", "42")]
    [InlineData("42", "42")]
    [InlineData("-1.5", "-1.5")]
    [InlineData("9007199254740992", "9007199254740992")]
    void should_emit_the_number_in_its_round_trip_spelling(string written, string expected)
    {
        var result = Generate(new("amount", SpecificationValueKind.Number, written));

        result.IsSuccess.ShouldBeTrue();
        result.Source.Split('\n').Select(line => line.Trim()).ShouldContain($"amount = {expected}");
    }

    [Theory]
    [InlineData("9007199254740993", SpecificationValueKind.Number)]
    [InlineData("123456789012345678901234567890", SpecificationValueKind.Number)]
    [InlineData("0.1234567890123456789", SpecificationValueKind.Number)]
    [InlineData("4.2e1", SpecificationValueKind.Number)]
    [InlineData("1e400", SpecificationValueKind.Number)]
    [InlineData("-0.0", SpecificationValueKind.Number)]
    [InlineData("42\n", SpecificationValueKind.Number)]
    [InlineData("9007199254740993", SpecificationValueKind.Collection)]
    [InlineData("9007199254740993", SpecificationValueKind.Composite)]
    void should_omit_only_the_scenario_with_the_unrepresentable_number(string written, SpecificationValueKind kind)
    {
        var number = new ValueSpec("amount", SpecificationValueKind.Number, written);
        var value = kind == SpecificationValueKind.Number ? number : new ValueSpec("items", kind, Children: [number]);
        var result = Generate(value);

        result.Graph.Specifications.Single().Definition.Name.ShouldEqual("ScenarioControl");
        result.Source.ShouldContain("specification ScenarioControl");
        result.Source.ShouldNotContain("specification ScenarioNumber");
        result.Diagnostics.Select(diagnostic => diagnostic.Code).ShouldNotContain(GenerationDiagnosticCodes.UnstableRoundTrip);
        var diagnostic = result.Diagnostics.Single(diagnostic => diagnostic.Code == GenerationDiagnosticCodes.UnsupportedSpecificationValue);
        diagnostic.Severity.ShouldEqual(GenerationDiagnosticSeverity.Error);
        diagnostic.Source.ShouldEqual(Range("Specs/Number.cs", 20));
    }

    GeneratedScreenplayDefinition Generate(ValueSpec value)
    {
        var then = new StepSpec(SpecificationStepPhase.Then, SpecificationStepKind.Event, _event, Values: EventValues());
        GenerationFact[] facts =
        [
            .. Artifact(ArtifactKind.Command, "RegisterAccount", "Register", GenerationSliceKind.StateChange, 1, properties: [Property("amount", "Decimal")]),
            .. Artifact(ArtifactKind.Event, "AccountRegistered", "Register", GenerationSliceKind.StateChange, 2, properties: [Property("name", "String")]),
            .. Scenario("Number", _command, [CommandWith(value), then]),
            .. Scenario("Control", _command, [CommandWith(new("amount", SpecificationValueKind.Number, "0")), then])
        ];
        GenerationFact[] scopedFacts = [.. facts.Select(fact => fact with { Id = new FactId { Value = $"{Adapter.Id}:{fact.Id.Value}" } })];
        var run = Completed(Adapter, scopedFacts);
        var descriptor = run.Descriptor with
        {
            EmittedFactCapabilities =
            [
                GenerationFactCapability.Artifact,
                GenerationFactCapability.ArtifactPlacement,
                GenerationFactCapability.SpecificationScenario,
                GenerationFactCapability.SpecificationStep,
                GenerationFactCapability.SpecificationValue
            ]
        };
        var admission = AdapterContributionAdmission.Admit(descriptor, Contribution(scopedFacts), new FixtureSourceAuthority());
        admission.Diagnostics.ShouldBeEmpty();
        var admitted = run with { Descriptor = descriptor, Execution = new AdapterExecutionCompleted { Contribution = admission.Snapshot! } };
        return Generator.Generate(Snapshot(admitted), new ScreenplayGenerationOptions { Domain = "Banking" });
    }

    StepSpec CommandWith(ValueSpec value) => new(SpecificationStepPhase.When, SpecificationStepKind.Command, _command, Values: [value]);

    sealed class FixtureSourceAuthority : ISourceAuthorityValidator
    {
        public bool IsAuthoritative(SourceRange source) => true;
    }
}
