// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using System.Text;
using Cratis.Screenplay.Diagnostics;
using Cratis.Screenplay.Syntax;
using Cratis.Screenplay.Syntax.Specifications;

namespace Cratis.Screenplay.Generation.for_GenerationReportMeaningProjector.given;

public class a_meaning_projection : Specification
{
    static readonly SourceLocation _at = SourceLocation.Start;

    private protected static Projection Project(ApplicationSyntax application)
    {
        var (entries, _, omissions, _, _) = GenerationReportMeaningProjector.Project(application);
        return new(
            entries.ToDictionary(entry => entry.Id, entry => Render(entry.Definition), StringComparer.Ordinal),
            [.. entries.Select(entry => entry.SliceKind)],
            [.. omissions.Select(omission => omission.Id)]);
    }

    protected static ApplicationSyntax Application(IEnumerable<ValidateSyntax> validations, SpecificationSyntax? specification = null) => Application(
        Slice([], [new("PlaceOrder", [], null, validations, [], null, _at)], [], specification is null ? [] : [specification]));

    /// <summary>
    /// Creates an application that holds every syntax type the projection reads, and states nothing that is omitted
    /// except the code validation, which cannot exist without its code.
    /// </summary>
    /// <returns>A new application that shares no node with an earlier one.</returns>
    protected static ApplicationSyntax Baseline()
    {
        PropertySyntax Property() => new("orderId", new("Uuid", false, false, _at), _at);
        PropertyMappingSyntax[] Values() => [new("orderId", new LiteralExpressionSyntax("1", _at), _at)];
        var file = new FileReferenceSyntax("Baseline.cs", _at);
        var command = new CommandSyntax(
            "PlaceOrder",
            [Property()],
            null,
            [
                new DeclarativeValidateSyntax([new("orderId", ValidationRuleKind.Rule, new PathExpressionSyntax("BeKnown", _at), "Unknown", _at)], _at),
                new CodeValidateSyntax(new("csharp", "return;", _at), _at),
                new FileValidateSyntax(file, _at)
            ],
            [new("OrderPlaced", null, [], _at)],
            new(file, null, _at),
            _at,
            Reads: [new("Order", "orderId", _at)]);
        var type = new TypeRefSyntax("String", false, false, _at);
        var query = new QuerySyntax("OrderById", type, new("orderId", type, _at), [new("tenant", type, _at)], null, _at, Performer: new(file, null, _at));
        var specification = new SpecificationSyntax("PlacingAnOrder", [new("OrderPlaced", Values(), _at)], new("PlaceOrder", Values(), _at), [new("OrderPlaced", Values(), _at)], [new("Refused", _at)], _at)
        {
            GivenReadModels = [new("Order", Values(), _at)],
            ThenReadModels = [new("Order", Values(), _at)],
            ThenQueries = [new("OrderById", Values(), [new(Values(), _at)], _at)]
        };
        var slice = Slice([new("OrderPlaced", [Property()], _at)], [command], [query], [specification]) with
        {
            ReadModels = [new("Order", [Property()], _at)],
            Reducers = [new("Orders", "Order", [new("OrderPlaced", null, null, _at)], _at)]
        };
        return Application(slice) with
        {
            Concepts = [new("Status", "Enum", [new("pii", _at, "Contact")], ["open"], _at)],
            Types = [new("Contact", [Property()], _at)]
        };
    }

    static ApplicationSyntax Application(SliceSyntax slice)
    {
        var feature = new FeatureSyntax("Orders", [], [slice], _at);
        return new([], [], [], [new("Sales", [], [feature], _at)], _at);
    }

    static SliceSyntax Slice(
        IEnumerable<EventSyntax> events,
        IEnumerable<CommandSyntax> commands,
        IEnumerable<QuerySyntax> queries,
        IEnumerable<SpecificationSyntax> specifications) =>
        new(SliceType.StateChange, "Place", events, commands, queries, [], [], [], [], [], specifications, _at);

    static string Render(GenerationReportObjectValue definition)
    {
        var output = new StringBuilder();
        GenerationReportCanonicalJson.MeaningValue(definition).Write(output);
        return output.ToString();
    }

    private protected sealed record Projection(IReadOnlyDictionary<string, string> Meaning, ImmutableArray<string?> SliceKinds, ImmutableArray<string> Omissions)
    {
        public string Snapshot() => string.Join('\n', Meaning.Select(entry => $"{entry.Key}={entry.Value}").Concat(SliceKinds).Concat(Omissions));
    }
}
