// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator.when_lowering_composite_declarations;

public class and_types_form_a_cycle : given.composite_declarations
{
    GeneratedScreenplayDefinition _result;

    void Because() => _result = Generate([
        Composite("A", Subject("A"), Property("b", "B", Subject("B"))),
        Composite("B", Subject("B"), Property("a", "A", Subject("A"))),
        Composite("C", Subject("C"), Property("c", "C", Subject("C"))),
        Composite("D", Subject("D"), Property("a", "PlainA", Subject("A"))),
        .. Event("IncidentLogged", "LogIncident", Property("item", "PlainA", Subject("A")))]);

    [Fact] void should_report_one_cycle_diagnostic_per_cycle() => _result.Diagnostics
        .Where(_ => _.Code == GenerationDiagnosticCodes.CyclicCompositeType &&
                    _.Severity == GenerationDiagnosticSeverity.Warning && _.Outcome == GenerationDiagnosticOutcome.Unsupported)
        .Select(_ => _.Subject!.Value)
        .Order(StringComparer.Ordinal)
        .ShouldEqual([Subject("A").Value, Subject("C").Value]);
    [Theory]
    [InlineData("A")]
    [InlineData("B")]
    [InlineData("C")]
    void should_not_declare_a_cyclic_type(string name) => (_result.Application.Types ?? []).Any(_ => _.Name == name).ShouldBeFalse();
    [Theory]
    [InlineData("A")]
    [InlineData("B")]
    [InlineData("C")]
    void should_account_for_the_omitted_type(string name) => _result.AdapterRun.Facts
        .Single(_ => _.Fact is ArtifactFact fact && fact.Subject == Subject(name)).Disposition.ShouldEqual(GenerationFactDisposition.OmittedWithDiagnostic);
    [Fact] void should_declare_the_acyclic_type() => _result.Source.ShouldContain("type D");
    [Fact] void should_keep_the_referencing_event() => _result.Source.ShouldContain("event IncidentLogged");
    [Fact] void should_keep_the_plain_type_name() => _result.Source.ShouldContain("item PlainA");
    [Fact] void should_keep_the_plain_type_name_in_the_acyclic_type() => _result.Source.ShouldContain("a PlainA");
}
