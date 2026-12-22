// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator.when_lowering_composite_declarations;

public class and_references_resolve_to_the_composite_subject : given.composite_declarations
{
    GeneratedScreenplayDefinition _result;

    void Because() => _result = Generate([
        Composite("Status", Subject("Shipping.Status"), Property("description", "String")),
        .. Event(
            "OrderPlaced",
            "PlaceOrder",
            Property("shippingStatus", "Status", Subject("Shipping.Status")),
            Property("previousStatus", "ShippingStatus", Subject("Shipping.Status")))
    ]);

    [Fact] void should_declare_the_composite() => (_result.Application.Types ?? []).Select(_ => _.Name).ShouldEqual(["Status"]);
    [Fact] void should_print_the_composite_name_instead_of_the_plain_name() => _result.Source.ShouldContain("previousStatus Status");
}
