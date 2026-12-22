// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator.when_lowering_composite_declarations;

public class and_types_are_nested : given.composite_declarations
{
    GeneratedScreenplayDefinition _result;

    void Because() => _result = Generate(NestedTypes());

    [Fact] void should_succeed() => _result.IsSuccess.ShouldBeTrue();
    [Fact] void should_declare_the_contact_type() => _result.Source.ShouldContain("type Contact");
    [Theory]
    [InlineData("Address")]
    [InlineData("Phone")]
    void should_declare_the_nested_type(string name) => _result.Source.ShouldContain($"type {name}");
    [Fact] void should_preserve_optionality() => _result.Source.ShouldContain("address Address optional");
    [Fact] void should_preserve_the_collection_shape() => _result.Source.ShouldContain("phones Phone[]");
    [Fact] void should_reference_the_composite_from_the_event() => _result.Source.ShouldContain("contact Contact");
    [Fact] void should_order_types_by_name() => (_result.Application.Types ?? []).Select(_ => _.Name).ShouldEqual(["Address", "Contact", "Phone"]);
    [Fact] void should_keep_the_type_file() => (_result.Application.Types?.Single(_ => _.Name == "Contact").File?.Path).ShouldEqual("Incidents/Contact.cs");
    [Theory]
    [InlineData("PLAY0165")]
    [InlineData(GenerationDiagnosticCodes.MissingConceptReference)]
    void should_not_report_a_type_resolution_diagnostic(string code) => _result.Diagnostics.Any(_ => _.Code == code).ShouldBeFalse();
}
