// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Screenplay.Diagnostics;
using Cratis.Screenplay.Generation.for_GenerationReportMeaningProjector.given;
using Cratis.Screenplay.Syntax;

namespace Cratis.Screenplay.Generation.for_GenerationReportMeaningProjector;

public class when_projecting_validation_rules : a_meaning_projection
{
    const string Command = "command:Sales.Orders.Place.PlaceOrder";

    IReadOnlyDictionary<ValidationRuleKind, Projection> _projections = null!;

    // Every kind has a path operand here, because only a named rule may turn a path into a predicate.
    void Because() => _projections = Enum.GetValues<ValidationRuleKind>().ToDictionary(kind => kind, kind => Project(Application(
        [new DeclarativeValidateSyntax([new("email", kind, new PathExpressionSyntax("backup", SourceLocation.Start), null, SourceLocation.Start)], SourceLocation.Start)])));

    [Fact]
    void should_only_represent_a_named_rule_as_a_predicate() => _projections
        .Where(projection => projection.Value.Meaning[Command].Contains("\"predicate\":\"backup\"", StringComparison.Ordinal))
        .Select(projection => projection.Key)
        .ShouldContainOnly(ValidationRuleKind.Rule);

    [Fact]
    void should_list_every_other_rule() => _projections
        .Where(projection => projection.Value.Omissions.SequenceEqual([$"{Command}#validations.rules"]))
        .Select(projection => projection.Key)
        .ShouldContainOnly([.. Enum.GetValues<ValidationRuleKind>().Where(kind => kind != ValidationRuleKind.Rule)]);
}
