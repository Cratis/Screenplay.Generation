// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator.when_lowering_composite_declarations;

public class and_type_names_conflict : given.composite_declarations
{
    GeneratedScreenplayDefinition _result;

    void Because() => _result = Generate(
    [
        .. Concept("OrderId", GenerationPrimitiveKind.Uuid).Facts,
        Composite("Contact", Subject("Contacts.First"), Property("name", "String")),
        Composite("Contact", Subject("Contacts.Second"), Property("phone", "String")),
        Composite("OrderId", Subject("Values.OrderId"), Property("value", "Uuid")),
        Composite("Date", Subject("Values.Date"), Property("value", "Date")),
        .. Event("IncidentLogged", "LogIncident", Property("contact", "Contact", Subject("Contacts.First")))
    ]);

    [Fact] void should_report_conflicting_names() => _result.Diagnostics.Count(_ =>
        _.Code == GenerationDiagnosticCodes.ConflictingCompositeTypeName &&
        _.Severity == GenerationDiagnosticSeverity.Error && _.Outcome == GenerationDiagnosticOutcome.Conflict).ShouldEqual(3);
    [Fact] void should_not_declare_conflicting_types() => (_result.Application.Types ?? []).ShouldBeEmpty();
    [Fact] void should_keep_the_concept() => _result.Source.ShouldContain("concept OrderId");
    [Fact] void should_keep_the_referencing_event() => _result.Source.ShouldContain("event IncidentLogged");
}
