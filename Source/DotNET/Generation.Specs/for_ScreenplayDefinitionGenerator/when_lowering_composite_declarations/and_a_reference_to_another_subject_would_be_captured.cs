// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator.when_lowering_composite_declarations;

public class and_a_reference_to_another_subject_would_be_captured : given.composite_declarations
{
    GeneratedScreenplayDefinition _result;

    void Because() => _result = Generate([
        Composite("Status", Subject("Shipping.Status"), Property("description", "String")),
        Composite("BillingStatus", Subject("Billing.Status"), Property("parent", "BillingStatus", Subject("Billing.Status"))),
        .. Event(
            "OrderPlaced",
            "PlaceOrder",
            Property("billingStatus", "Status", Subject("Billing.Status")),
            Property("shippingStatus", "ShippingStatus", Subject("Shipping.Status")))
    ]);

    [Fact] void should_report_the_capture_as_a_conflict() => _result.Diagnostics.Count(_ =>
        _.Code == GenerationDiagnosticCodes.ConflictingCompositeTypeName &&
        _.Severity == GenerationDiagnosticSeverity.Error && _.Outcome == GenerationDiagnosticOutcome.Conflict &&
        _.Subject == Subject("Shipping.Status")).ShouldEqual(1);
    [Fact] void should_omit_the_composite() => (_result.Application.Types ?? []).ShouldBeEmpty();
    [Theory]
    [InlineData("billingStatus Status")]
    [InlineData("shippingStatus ShippingStatus")]
    void should_print_the_plain_type_name(string field) => _result.Source.ShouldContain(field);
}
