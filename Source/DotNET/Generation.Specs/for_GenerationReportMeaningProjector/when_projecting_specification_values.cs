// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Screenplay.Diagnostics;
using Cratis.Screenplay.Generation.for_GenerationReportMeaningProjector.given;
using Cratis.Screenplay.Syntax;
using Cratis.Screenplay.Syntax.Specifications;

namespace Cratis.Screenplay.Generation.for_GenerationReportMeaningProjector;

public class when_projecting_specification_values : a_meaning_projection
{
    const string SpecificationId = "specification:Sales.Orders.Place.PlacingAnOrder";

    static readonly string[] _parts =
    [
        $"{SpecificationId}#given.for",
        $"{SpecificationId}#given.values",
        $"{SpecificationId}#thenQueries.arguments",
        $"{SpecificationId}#thenQueries.results.properties",
        $"{SpecificationId}#when.for",
        $"{SpecificationId}#when.values"
    ];

    IReadOnlyDictionary<Type, Projection> _projections = null!;
    Projection _unknownLiteral = null!;

    void Because()
    {
        _projections = SyntaxSamples.ConcreteTypes(typeof(ExpressionSyntax)).ToDictionary(type => type, type => Project(With((ExpressionSyntax)SyntaxSamples.Other(type, null))));
        _unknownLiteral = Project(With(new LiteralExpressionSyntax(1.5m, SourceLocation.Start)));
    }

    [Fact]
    void should_represent_only_literals() => _projections
        .Where(projection => projection.Value.Omissions.IsEmpty)
        .Select(projection => projection.Key)
        .ShouldContainOnly(typeof(LiteralExpressionSyntax));

    [Fact]
    void should_list_every_place_that_holds_another_expression() => _projections
        .Where(projection => projection.Key != typeof(LiteralExpressionSyntax) && !projection.Value.Omissions.SequenceEqual(_parts))
        .Select(projection => projection.Key)
        .ShouldBeEmpty();

    [Fact] void should_list_a_literal_of_an_unknown_type() => _unknownLiteral.Omissions.ToArray().ShouldEqual(_parts);

    static ApplicationSyntax With(ExpressionSyntax expression)
    {
        var at = SourceLocation.Start;
        PropertyMappingSyntax[] values = [new("orderId", expression, at)];
        return Application([], new("PlacingAnOrder", [new("OrderPlaced", values, at) { For = expression }], new("PlaceOrder", values, at) { For = expression }, [], [], at)
        {
            ThenQueries = [new("OrderById", values, [new(values, at)], at)]
        });
    }
}
