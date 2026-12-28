// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using System.Globalization;
using Cratis.Screenplay.Syntax;
using Cratis.Screenplay.Syntax.Specifications;
using static Cratis.Screenplay.Generation.GenerationReportCanonicalJson;

namespace Cratis.Screenplay.Generation;

static class GenerationReportMeaningProjector
{
    public static GenerationReportProjection Project(ApplicationSyntax application, GenerationReportUnknownSyntax? unknown = null)
    {
        var declarations = application.Concepts.Select(concept => Declaration(concept, "concept", concept.Name, Concept(concept), []))
            .Concat((application.Types ?? []).Select(type => Declaration(type, "type", type.Name, Properties(type.Properties), [])))
            .Concat(application.Modules.SelectMany(module => module.Features.SelectMany(feature => Feature(feature, [module.Name]))))
            .ToArray();
        var (entries, ids) = Identify(declarations);
        var (omissions, omitted) = new GenerationReportOmissionProjector(ids, unknown).Project(application);
        return new(
            entries,
            ids,
            omissions,
            [
                .. declarations.Select(declaration => new GenerationReportDeclaration(declaration.Meaning.Kind, declaration.Address, ids[declaration.Node], IsOmitted: false)),
                .. omitted
            ],
            declarations.Any(declaration => !declaration.HasValidIdentifier));
    }

    // Syntax records have value equality, so declarations are told apart by reference.
    static (ImmutableArray<GenerationReportMeaning> Entries, IReadOnlyDictionary<object, string> Ids) Identify(ProjectedDeclaration[] declarations)
    {
        var entries = ImmutableArray.CreateBuilder<GenerationReportMeaning>();
        var ids = new Dictionary<object, string>(ReferenceEqualityComparer.Instance);
        foreach (var named in declarations.GroupBy(declaration => declaration.Meaning.Id, StringComparer.Ordinal))
        {
            var sameName = named.ToArray();
            var contents = sameName.Length == 1
                ? sameName.ToLookup(_ => string.Empty, StringComparer.Ordinal)
                : sameName.ToLookup(declaration => GenerationReportMeaningSchema.ContentDigest(declaration.Meaning), StringComparer.Ordinal);
            foreach (var content in contents)
            {
                var entry = content.First().Meaning;
                if (contents.Count > 1)
                {
                    entry = entry with { Id = $"{entry.Id}~{content.Key}" };
                }

                entries.Add(entry);
                foreach (var declaration in content)
                {
                    ids[declaration.Node] = entry.Id;
                }
            }
        }

        return (entries.ToImmutable(), ids);
    }

    static IEnumerable<ProjectedDeclaration> Feature(FeatureSyntax feature, string[] parent)
    {
        string[] scope = [.. parent, feature.Name];
        return feature.Features.SelectMany(child => Feature(child, scope))
            .Concat(feature.Slices.SelectMany(slice => Slice(slice, [.. scope, slice.Name])));
    }

    static IEnumerable<ProjectedDeclaration> Slice(SliceSyntax slice, string[] scope)
    {
        var kind = CamelCase(slice.Type);
        return slice.Commands.Select(command => Declaration(command, "command", command.Name, Command(command), scope, kind))
            .Concat(slice.Events.Select(item => Declaration(item, "event", item.Name, Properties(item.Properties), scope, kind)))
            .Concat(slice.Queries.Select(query => Declaration(query, "query", query.Name, Query(query), scope, kind)))
            .Concat((slice.ReadModels ?? []).Select(model => Declaration(model, "readModel", model.Name, Properties(model.Properties), scope, kind)))
            .Concat((slice.Reducers ?? []).Select(reducer => Declaration(reducer, "reducer", reducer.Name, Reducer(reducer), scope, kind)))
            .Concat(slice.Specifications.Select(specification => Declaration(specification, "specification", specification.Name, Specification(specification), scope, kind)));
    }

    static ProjectedDeclaration Declaration(object node, string kind, string name, GenerationReportObjectValue definition, string[] scope, string? sliceKind = null) =>
        new(
            node,
            [.. scope, name],
            new()
            {
                Id = $"{kind}:{string.Join('.', scope.Append(name))}",
                Kind = kind,
                SliceKind = sliceKind,
                Definition = definition
            },
            scope.Append(name).All(segment => GenerationReportMeaningSchema.IsIdentifier(segment, kind)));

    static GenerationReportObjectValue Concept(ConceptSyntax concept) => Define(
        ("type", Text(concept.Type)),
        ("values", concept.IsEnum ? Items(concept.Values.Select((value, index) => Define(
            ("name", Text(value)),
            ("number", concept.ValueNumbers is { } numbers ? new GenerationReportIntegerValue { Value = numbers.ElementAt(index) } : null)))) : null),
        ("attributes", Items(concept.Attributes.Select(attribute => Define(("name", Text(attribute.Name)), ("reason", Text(attribute.Reason)))))),
        ("validations", Validations(concept.Validations ?? [])));

    static GenerationReportObjectValue Properties(IEnumerable<PropertySyntax> properties) => Define(("properties", Items(properties.Select(Property))));

    static GenerationReportObjectValue Command(CommandSyntax command) => Define(
        ("properties", Items(command.Properties.Select(Property))),
        ("validations", Validations(command.Validations)),
        ("produces", Items(command.Produces.Select(produce => Define(("event", Text(produce.Event)))))),
        ("reads", Items((command.Reads ?? []).Select(read => Define(("readModel", Text(read.ReadModel)), ("sourceMember", Text(read.By)))))));

    static GenerationReportObjectValue Query(QuerySyntax query) => Define(
        ("returns", TypeUse(query.ReturnType)),
        ("by", query.By is { } by ? Parameter(by) : null),
        ("parameters", Items(query.Filters.Select(Parameter))));

    static GenerationReportObjectValue Reducer(ReducerSyntax reducer) => Define(
        ("readModel", Text(reducer.ReadModel)),
        ("rules", Items(reducer.Rules.Select(rule => Define(("event", Text(rule.Event)))))));

    static GenerationReportArrayValue Validations(IEnumerable<ValidateSyntax> validations) => Items(validations
        .OfType<DeclarativeValidateSyntax>()
        .SelectMany(validation => validation.Rules)
        .Where(GenerationReportSyntaxCoverage.IsRepresented)
        .Select(rule => Define(
            ("property", Text(rule.Property)),
            ("predicate", Text((rule.Value as PathExpressionSyntax)?.Path)),
            ("message", Text(rule.Message)))));

    static GenerationReportObjectValue TypeUse(TypeRefSyntax type) => Define(
        ("type", Text(type.Name)),
        ("collection", Flag(type.IsCollection)),
        ("optional", Flag(type.IsOptional)));

    static GenerationReportObjectValue Property(PropertySyntax property) => Define(
        ("name", Text(property.Name)),
        ("type", Text(property.Type.Name)),
        ("collection", Flag(property.Type.IsCollection)),
        ("optional", Flag(property.Type.IsOptional)),
        ("identifier", Flag(property.IsIdentifier || property.IsKey)));

    static GenerationReportObjectValue Parameter(QueryParameterSyntax parameter)
    {
        var type = TypeUse(parameter.Type);
        return type with { Members = type.Members.Add("name", new GenerationReportTextValue { Value = parameter.Name }) };
    }

    static GenerationReportObjectValue Specification(SpecificationSyntax specification) => Define(("steps", Items(Steps(specification))));

    static IEnumerable<GenerationReportObjectValue> Steps(SpecificationSyntax specification) =>
        specification.Given.Select(item => EventStep("given", item))
            .Concat((specification.GivenReadModels ?? []).Select(model => ReadModelStep("given", model)))
            .Concat(specification.When is { } command ? [MappedStep("when", "command", command.CommandType, command.Values, command.For)] : [])
            .Concat(specification.ThenEvents.Select(item => EventStep("then", item)))
            .Concat((specification.ThenReadModels ?? []).Select(model => ReadModelStep("then", model)))
            .Concat(specification.ThenQueries.Select(QueryStep))
            .Concat(specification.ThenErrors.Select(error => Define(("phase", Text("then")), ("kind", Text("error")), ("error", Text(error.Name)))));

    static GenerationReportObjectValue EventStep(string phase, SpecificationEventSyntax item) =>
        MappedStep(phase, "event", item.EventType, item.Values, item.For);

    static GenerationReportObjectValue ReadModelStep(string phase, SpecificationReadModelSyntax item) =>
        MappedStep(phase, "readModel", item.Name, item.Properties);

    static GenerationReportObjectValue MappedStep(
        string phase,
        string kind,
        string artifact,
        IEnumerable<PropertyMappingSyntax> values,
        ExpressionSyntax? eventSource = null) => Define(
            ("phase", Text(phase)),
            ("kind", Text(kind)),
            ("artifact", Text(artifact)),
            ("eventSource", eventSource is null ? null : Literal(eventSource)),
            ("values", Mappings(values)));

    static GenerationReportObjectValue QueryStep(SpecificationQuerySyntax query) => Define(
        ("phase", Text("then")),
        ("kind", Text("query")),
        ("artifact", Text(query.Query)),
        ("arguments", Mappings(query.Arguments)),
        ("results", Items(query.Results.Select(result => Define(("values", Mappings(result.Properties)))))));

    static GenerationReportArrayValue Mappings(IEnumerable<PropertyMappingSyntax> mappings) => Items(mappings
        .Where(GenerationReportSyntaxCoverage.IsRepresented)
        .Select(mapping => Define(
            ("name", Text(mapping.Property)),
            ("value", Literal(mapping.Source)))));

    static GenerationReportObjectValue? Literal(ExpressionSyntax expression) => expression is not LiteralExpressionSyntax literal ? null : literal.Value switch
    {
        null => Define(("kind", Text("null"))),
        string text => Define(("kind", Text("text")), ("value", Text(text))),
        bool boolean => Define(("kind", Text("boolean")), ("value", new GenerationReportBooleanValue { Value = boolean })),
        double number => Define(("kind", Text("number")), ("value", Text(number.ToString("R", CultureInfo.InvariantCulture)))),
        _ => null
    };

    static GenerationReportObjectValue Define(params (string Name, GenerationReportValue? Value)[] members) => new()
    {
        Members = members.Where(member => member.Value is not null)
            .ToImmutableSortedDictionary(member => member.Name, member => member.Value!, StringComparer.Ordinal)
    };

    static GenerationReportArrayValue Items(IEnumerable<GenerationReportValue> values) => new() { Items = [.. values] };

    static GenerationReportTextValue? Text(string? value) => value is null ? null : new() { Value = value };

    static GenerationReportBooleanValue? Flag(bool set) => set ? new() { Value = true } : null;

    readonly record struct ProjectedDeclaration(object Node, ImmutableArray<string> Address, GenerationReportMeaning Meaning, bool HasValidIdentifier);
}
