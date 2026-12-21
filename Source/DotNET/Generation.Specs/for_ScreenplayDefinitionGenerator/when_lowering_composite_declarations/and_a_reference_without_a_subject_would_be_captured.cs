// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator.when_lowering_composite_declarations;

public class and_a_reference_without_a_subject_would_be_captured : given.composite_declarations
{
    GeneratedScreenplayDefinition _result;

    void Because() => _result = Generate([
        Composite("Status", Subject("Shipping.Status"), Property("description", "String")),
        Composite("OrderStatus", Subject("Legacy.OrderStatus"), Property("code", "String")),
        Composite("Order", Subject("Order"), Property("status", "Status"), Property("previousStatus", "OrderStatus", Subject("Shipping.Status"))),
        .. Event("OrderPlaced", "PlaceOrder", Property("order", "Order", Subject("Order")))
    ]);

    [Fact] void should_report_the_capture_as_a_conflict() => _result.Diagnostics.Count(_ =>
        _.Code == GenerationDiagnosticCodes.ConflictingCompositeTypeName &&
        _.Severity == GenerationDiagnosticSeverity.Error && _.Outcome == GenerationDiagnosticOutcome.Conflict &&
        _.Subject == Subject("Shipping.Status")).ShouldEqual(1);
    [Fact] void should_report_a_conflict_for_the_exposed_plain_name() => _result.Diagnostics.Any(_ =>
        _.Code == GenerationDiagnosticCodes.ConflictingCompositeTypeName && _.Subject == Subject("Legacy.OrderStatus")).ShouldBeTrue();
    [Fact] void should_keep_the_unambiguous_type() => (_result.Application.Types ?? []).Select(_ => _.Name).ShouldEqual(["Order"]);
}
