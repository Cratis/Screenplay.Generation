// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Screenplay.Syntax;
using static Cratis.Screenplay.Generation.LoweringSupport;

namespace Cratis.Screenplay.Generation;

/// <summary>
/// Lowers placed artifacts into the Screenplay commands, events, queries, read models and reducers of a slice.
/// </summary>
internal static class ArtifactLowering
{
    public static CommandSyntax BuildCommand(ArtifactDefinition definition, LoweringContext context)
    {
        var productionRelationships = context.RelationshipsFrom(definition.Key, RelationshipKind.Produces);
        var imperativeProductionRelationships = productionRelationships
            .Where(_ => _.Key.Discriminator == "imperative")
            .ToArray();
        var hasImperativeProduction = imperativeProductionRelationships.Length > 0;
        var loweredProductionRelationships = EmittedProductions.Of(productionRelationships)
            .Select(_ => (Relationship: _, Name: context.ArtifactName(_.Key.Target, ArtifactKind.Event, _.Key.TargetScope)))
            .Where(_ => _.Name is not null)
            .ToArray();
        var produces = loweredProductionRelationships
            .GroupBy(_ => _.Name!, _ => _.Relationship, StringComparer.Ordinal)
            .OrderBy(_ => _.Key, StringComparer.Ordinal)
            .Select(_ => new ProducesSyntax(_.Key, null, ProductionMappingLowering.Build(definition, _.Key, [.. _], context), Generated))
            .ToArray();
        var loweredReadRelationships = context.RelationshipsFrom(definition.Key, RelationshipKind.Reads)
            .Select(_ => (Relationship: _, Name: context.ArtifactName(_.Key.Target, ArtifactKind.ReadModel, _.Key.TargetScope)))
            .Where(_ => _.Name is not null)
            .ToArray();
        var reads = loweredReadRelationships
            .Select(_ => new ReadsSyntax(_.Name!, _.Relationship.SourceMember, Generated))
            .ToArray();
        MarkLowered(
            context,
            definition,
            [.. loweredProductionRelationships.Select(_ => _.Relationship), .. loweredReadRelationships.Select(_ => _.Relationship)]);

        var handler = (produces.Length == 0 || hasImperativeProduction) && definition.File is not null
            ? new HandlerSyntax(FileFrom(definition.File), null, Generated)
            : null;
        if (handler is not null)
        {
            // An imperative production is represented by the handler, so it links to no declaration.
            foreach (var relationship in imperativeProductionRelationships)
            {
                context.Sink.Coverage.Lowered(GenerationFactSemanticKey.Relationship(relationship));
            }
        }

        return new(
            definition.Name,
            BuildProperties(definition, context),
            null,
            context.ValidationsFor(definition),
            produces,
            handler,
            Generated,
            Description: definition.Description,
            Reads: reads);
    }

    public static QuerySyntax? BuildQuery(ArtifactDefinition definition, LoweringContext context)
    {
        var returns = context.RelationshipsFrom(definition.Key, RelationshipKind.Returns);
        var returnType = QueryReturnType(returns, context);
        if (returnType is null)
        {
            Omit(context, definition, $"Query '{definition.Name}' was omitted because it does not return exactly one known read model");
            return null;
        }

        var identifyingProperty = definition.Properties.FirstOrDefault(_ => _.IsIdentifier);
        var by = identifyingProperty is null
            ? null
            : new QueryParameterSyntax(identifyingProperty.Name, BuildType(identifyingProperty.Type, context), Generated);
        var filters = definition.Properties
            .Where(_ => _ != identifyingProperty)
            .Select(_ => new QueryParameterSyntax(_.Name, BuildType(_.Type, context), Generated))
            .ToArray();
        var relationship = returns[0];
        var declaration = GenerationFactSemanticKey.Artifact(definition);
        context.Sink.Coverage.Lowered(GenerationFactSemanticKey.Relationship(relationship), declaration);

        // Only the property printed as the query key shows that it identifies.
        foreach (var property in definition.Properties)
        {
            context.Sink.Coverage.Printed(declaration, property.Name, context.TypeTarget(property.Type), property == identifyingProperty);
        }

        return new(
            definition.Name,
            new TypeRefSyntax(returnType, relationship.IsCollection, relationship.IsOptional, Generated),
            by,
            filters,
            null,
            Generated,
            definition.Description,
            definition.File is null ? null : new PerformerSyntax(FileFrom(definition.File), null, Generated));
    }

    public static EventSyntax BuildEvent(ArtifactDefinition definition, LoweringContext context) => new(
        definition.Name,
        BuildProperties(definition, context),
        Generated)
    {
        File = FileFrom(definition.File)
    };

    public static ReadModelSyntax BuildReadModel(ArtifactDefinition definition, LoweringContext context) => new(
        definition.Name,
        BuildProperties(definition, context),
        Generated,
        definition.Description)
    {
        File = FileFrom(definition.File)
    };

    public static ReducerSyntax? BuildReducer(ArtifactDefinition definition, LoweringContext context)
    {
        var builds = context.RelationshipsFrom(definition.Key, RelationshipKind.Builds);
        var consumes = context.RelationshipsFrom(definition.Key, RelationshipKind.Consumes);
        var readModel = builds.Length == 1
            ? context.ArtifactName(builds[0].Key.Target, ArtifactKind.ReadModel, builds[0].Key.TargetScope)
            : null;
        if (readModel is null || consumes.Length == 0)
        {
            Omit(context, definition, $"Reducer '{definition.Name}' was omitted because it does not identify exactly one read model and at least one consumed event");
            return null;
        }

        var loweredConsumes = consumes
            .Where(_ => context.ArtifactName(_.Key.Target, ArtifactKind.Event, _.Key.TargetScope) is not null)
            .ToArray();
        var rules = loweredConsumes
            .Select(_ => context.ArtifactName(_.Key.Target, ArtifactKind.Event, _.Key.TargetScope)!)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .Select(_ => new ReducerRuleSyntax(_, FileFrom(definition.File), null, Generated))
            .ToArray();
        if (rules.Length == 0)
        {
            Omit(context, definition, $"Reducer '{definition.Name}' was omitted because none of its consumed event subjects resolve to event artifacts");
            return null;
        }

        MarkLowered(context, definition, [builds[0], .. loweredConsumes]);

        return new(definition.Name, readModel, rules, Generated, definition.Description);
    }

    internal static string? QueryReturnType(RelationshipDefinition[] returns, LoweringContext context) => returns.Length == 1
        ? context.ArtifactName(returns[0].Key.Target, ArtifactKind.ReadModel, returns[0].Key.TargetScope)
        : null;

    internal static PropertySyntax[] BuildProperties(ArtifactDefinition definition, LoweringContext context)
    {
        var declaration = GenerationFactSemanticKey.Artifact(definition);
        var isReadModel = definition.Key.Kind == ArtifactKind.ReadModel;
        return
        [
            .. definition.Properties.Select(property =>
            {
                var syntax = new PropertySyntax(property.Name, BuildType(property.Type, context), Generated, property.IsIdentifier && !isReadModel)
                {
                    IsKey = property.IsIdentifier && isReadModel
                };
                context.Sink.Coverage.Printed(declaration, property.Name, context.TypeTarget(property.Type), syntax.IsIdentifier || syntax.IsKey);
                return syntax;
            })
        ];
    }

    internal static TypeRefSyntax BuildType(TypeReferenceDefinition type, LoweringContext context) => new(
        context.TypeName(type),
        type.IsCollection,
        type.IsOptional,
        Generated);

    static void Omit(LoweringContext context, ArtifactDefinition definition, string message) =>
        context.Sink.Omit(
            Warning(GenerationDiagnosticCodes.IncompleteArtifact, GenerationDiagnosticOutcome.Unknown, message) with
            {
                Subject = definition.Key.Subject
            },
            GenerationFactSemanticKey.Artifact(definition));

    static void MarkLowered(LoweringContext context, ArtifactDefinition owner, IEnumerable<RelationshipDefinition> relationships)
    {
        var declaration = GenerationFactSemanticKey.Artifact(owner);
        foreach (var relationship in relationships)
        {
            context.Sink.Coverage.Lowered(GenerationFactSemanticKey.Relationship(relationship), declaration);
        }
    }
}
