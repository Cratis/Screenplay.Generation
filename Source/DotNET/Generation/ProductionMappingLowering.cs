// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Screenplay.Syntax;
using static Cratis.Screenplay.Generation.LoweringSupport;

namespace Cratis.Screenplay.Generation;

/// <summary>
/// Lowers the property mappings of one 'produces' line and reports the ones that cannot be written.
/// </summary>
internal static class ProductionMappingLowering
{
    public static PropertyMappingSyntax[] Build(
        ArtifactDefinition command,
        string eventName,
        IReadOnlyCollection<RelationshipDefinition> productions,
        LoweringContext context)
    {
        var stated = productions.Select(_ => context.ProductionMappingFor(_.Key)).OfType<ResolvedProductionMapping>().ToArray();
        var target = productions.First().Key;

        if (!CanMap(stated) ||
            context.Artifact(target.Target, ArtifactKind.Event, target.TargetScope) is not { } produced)
        {
            return [];
        }

        var production = new Production(command, eventName, produced, stated, context);
        PropertyMappingSyntax[] mappings = [.. produced.Properties.Select(production.Map).OfType<PropertyMappingSyntax>()];
        production.ReportUnknownEventProperties();
        production.MarkLowered(mappings);

        return mappings;
    }

    // Without a fact nothing is claimed, and a disagreement is already reported by the resolver.
    static bool CanMap(ResolvedProductionMapping[] stated) =>
        stated.Length > 0 && !stated.Any(_ => _.IsConflicted);

    sealed class Production(
        ArtifactDefinition command,
        string eventName,
        ArtifactDefinition produced,
        ResolvedProductionMapping[] stated,
        LoweringContext context)
    {
        public PropertyMappingSyntax? Map(PropertyDefinition property)
        {
            var mapping = Usable(property);
            if (mapping is null && !property.Type.IsOptional)
            {
                Report(
                    GenerationDiagnosticCodes.MissingEventPropertyMapping,
                    GenerationDiagnosticOutcome.Unknown,
                    $"Command '{command.Name}' produces '{eventName}' without a mapping for required property '{property.Name}'",
                    stated);
            }

            return mapping is null
                ? null
                : new PropertyMappingSyntax(property.Name, new PathExpressionSyntax(mapping.SourceProperty, Generated), Generated);
        }

        public void ReportUnknownEventProperties()
        {
            var unknown = stated
                .SelectMany(_ => _.Definitions[0].Mappings)
                .Select(_ => _.EventProperty)
                .Where(name => !produced.Properties.Any(property => property.Name == name))
                .Distinct(StringComparer.Ordinal)
                .Order(StringComparer.Ordinal);
            foreach (var name in unknown)
            {
                Unusable(name, "the event has no such property");
            }
        }

        public void MarkLowered(IReadOnlyCollection<PropertyMappingSyntax> written)
        {
            var declaration = GenerationFactSemanticKey.Artifact(command);
            var nothingToWrite = produced.Properties.All(_ => _.Type.IsOptional);
            foreach (var definition in stated.Select(_ => _.Definitions[0]))
            {
                var isWritten = definition.Mappings.Any(mapping => written.Any(_ => _.Property == mapping.EventProperty));
                var isComplete = definition.Mappings.Count == 0 && nothingToWrite;
                if (isWritten || isComplete)
                {
                    context.Sink.Coverage.Lowered(GenerationFactSemanticKey.ProductionMapping(definition), declaration);
                }
            }
        }

        EventPropertyMapping? Usable(PropertyDefinition property)
        {
            var candidates = stated
                .Select(_ => _.Definitions[0].Mappings.FirstOrDefault(mapping => mapping.EventProperty == property.Name))
                .Distinct()
                .ToArray();
            if (candidates is [null])
            {
                return null;
            }

            if (candidates is not [{ } mapping])
            {
                Unusable(property.Name, "the productions of the event state different mappings", stated);
                return null;
            }

            var source = command.Properties.FirstOrDefault(_ => _.Name == mapping.SourceProperty);
            if (source is null)
            {
                Unusable(property.Name, $"the command has no property '{mapping.SourceProperty}'");
                return null;
            }

            if (!Fits(source.Type, property.Type))
            {
                Unusable(property.Name, $"the type of command property '{mapping.SourceProperty}' does not fit");
                return null;
            }

            return mapping;
        }

        bool Fits(TypeReferenceDefinition source, TypeReferenceDefinition target) =>
            source.IsCollection == target.IsCollection &&
            context.TypeName(source) == context.TypeName(target) &&
            (!source.IsOptional || target.IsOptional);

        void Unusable(string property, string reason, IEnumerable<ResolvedProductionMapping>? about = null) => Report(
            GenerationDiagnosticCodes.UnusableEventPropertyMapping,
            GenerationDiagnosticOutcome.Unsupported,
            $"Command '{command.Name}' produces '{eventName}' with an unusable mapping for property '{property}': {reason}",
            about ?? stated.Where(_ => _.Definitions[0].Mappings.Any(mapping => mapping.EventProperty == property)));

        void Report(string code, GenerationDiagnosticOutcome outcome, string message, IEnumerable<ResolvedProductionMapping> about)
        {
            var mappings = about.ToArray();
            context.Sink.Omit(
                Warning(code, outcome, message) with
                {
                    Subject = command.Key.Subject,
                    Source = mappings.Select(_ => _.Source).FirstOrDefault(_ => _ is not null)
                },
                [.. mappings.Select(_ => GenerationFactSemanticKey.ProductionMapping(_.Definitions[0]))]);
        }
    }
}
