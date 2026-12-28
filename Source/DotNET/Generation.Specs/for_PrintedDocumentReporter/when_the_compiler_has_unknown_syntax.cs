// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Screenplay.Syntax;

namespace Cratis.Screenplay.Generation.for_PrintedDocumentReporter;

public class when_the_compiler_has_unknown_syntax : given.a_printed_document
{
    Dictionary<string, string[]> _omissions = null!;

    void Because()
    {
        var reporters = new Dictionary<string, PrintedDocumentReporter>(StringComparer.Ordinal)
        {
            ["declaration-member"] = Lacking(typeof(EventSyntax), nameof(EventSyntax.Properties)),
            ["nested-member"] = Lacking(typeof(PropertySyntax), nameof(PropertySyntax.Type)),
            ["false-flag"] = Lacking(typeof(PropertySyntax), nameof(PropertySyntax.IsIdentifier)),
            ["node-kind"] = Lacking(typeof(PropertySyntax)),
            ["container-member"] = Lacking(typeof(SliceSyntax), nameof(SliceSyntax.Events)),
            ["application-member"] = Lacking(typeof(ApplicationSyntax), nameof(ApplicationSyntax.Domain))
        };
        _omissions = reporters.ToDictionary(entry => entry.Key, entry => OmissionIds(entry.Value.Report(Input)), StringComparer.Ordinal);
    }

    [Theory]
    [InlineData("declaration-member", "event:Sales.Orders.Place.OrderPlaced#properties")]
    [InlineData("nested-member", "event:Sales.Orders.Place.OrderPlaced#properties.type")]
    [InlineData("false-flag", "event:Sales.Orders.Place.OrderPlaced#properties.isIdentifier")]
    [InlineData("node-kind", "event:Sales.Orders.Place.OrderPlaced#properties")]
    [InlineData("container-member", "slice:Sales.Orders.Place#events")]
    [InlineData("application-member", "application#domain")]
    void should_list_it_as_omitted(string unknown, string omission) => _omissions[unknown].ShouldContain(omission);
}
