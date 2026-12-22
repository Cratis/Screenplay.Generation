// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator;

public class when_specification_event_sources_are_concept_identified : given.a_specification_fixture
{
    const string AccountId = "3f2504e0-4f89-11d3-9a0c-0305e82c3301";
    GeneratedScreenplayDefinition _uuid = null!;
    GeneratedScreenplayDefinition _number = null!;
    GeneratedScreenplayDefinition _text = null!;

    void Because()
    {
        _uuid = Generate("AccountId", GenerationPrimitiveKind.Uuid, SpecificationValueKind.Text, AccountId);
        _number = Generate("AccountNumber", GenerationPrimitiveKind.WholeNumber, SpecificationValueKind.Number, "42");
        _text = Generate("AccountCode", GenerationPrimitiveKind.Text, SpecificationValueKind.Text, "acct-1");
    }

    [Fact] void should_admit_the_uuid_concept_sources() => Unsupported(_uuid).ShouldBeEmpty();
    [Fact] void should_admit_the_int_concept_sources() => Unsupported(_number).ShouldBeEmpty();
    [Fact] void should_admit_the_string_concept_sources() => Unsupported(_text).ShouldBeEmpty();
    [Fact] void should_lower_the_uuid_concept_sources() => _uuid.Source.ShouldContain($"for \"{AccountId}\"");
    [Fact] void should_lower_the_int_concept_sources() => _number.Source.ShouldContain("for 42");
    [Fact] void should_lower_the_string_concept_sources() => _text.Source.ShouldContain("for \"acct-1\"");
    [Fact] void should_have_no_semantic_errors_for_the_uuid_concept() => SpecificationErrors(_uuid.Source).ShouldEqual(0);
    [Fact] void should_have_no_semantic_errors_for_the_int_concept() => SpecificationErrors(_number.Source).ShouldEqual(0);
    [Fact] void should_have_no_semantic_errors_for_the_string_concept() => SpecificationErrors(_text.Source).ShouldEqual(0);

    static GenerationDiagnostic[] Unsupported(GeneratedScreenplayDefinition result) =>
        [
            .. result.Diagnostics.Where(_ =>
                string.Equals(_.Code, GenerationDiagnosticCodes.UnsupportedSpecificationEventSource, StringComparison.Ordinal) ||
                string.Equals(_.Code, GenerationDiagnosticCodes.IncompleteSpecificationScenario, StringComparison.Ordinal))
        ];

    GeneratedScreenplayDefinition Generate(string concept, GenerationPrimitiveKind primitive, SpecificationValueKind kind, string id)
    {
        var (subject, facts) = Concept(concept, primitive);
        var source = new SpecificationEventSource { Kind = kind, Scalar = id };
        return Generator.Generate(
            Snapshot(Completed(Adapter, [
                .. facts,
                .. IdentifiedArtifacts(new TypeReferenceDefinition { Name = concept, Subject = subject }),
                .. Scenario("C01", _command, [
                    new(SpecificationStepPhase.Given, SpecificationStepKind.Event, _event, Values: EventValues(), EventSource: source),
                    new(SpecificationStepPhase.When, SpecificationStepKind.Command, _command, Values: CommandValues(kind, id), EventSource: source),
                    new(SpecificationStepPhase.Then, SpecificationStepKind.Event, _event, Values: EventValues(), EventSource: source)])])),
            new ScreenplayGenerationOptions { Domain = "Banking" });
    }
}
