// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;

namespace Cratis.Screenplay.Generation.DotNet;

/// <summary>
/// Represents the composite declarations and member observations reachable from an adapter's admitted artifacts.
/// </summary>
/// <param name="Facts">The nominated composite declarations and their granular member facts.</param>
/// <param name="Diagnostics">The field types that cannot be represented as composite values.</param>
public sealed record DotNetCompositeTypeClosure(IReadOnlyList<GenerationFact> Facts, IReadOnlyList<GenerationDiagnostic> Diagnostics);

/// <summary>
/// Nominates authored composite value types reached through public readable instance properties.
/// </summary>
public static class DotNetCompositeTypeFacts
{
    /// <summary>
    /// Emits the declaration closure of an adapter's already admitted artifact types, without nominating enums or artifacts as values.
    /// </summary>
    /// <param name="roots">The exact admitted artifact types.</param>
    /// <param name="declared">The subjects already nominated as concepts or enums.</param>
    /// <param name="context">The analyzed projects establishing authored origin and exact type subjects.</param>
    /// <param name="adapter">The adapter producing the facts and diagnostics.</param>
    /// <returns>The canonically ordered declarations, member facts, and unsupported field-type diagnostics.</returns>
    public static DotNetCompositeTypeClosure Emit(
        IReadOnlyList<INamedTypeSymbol> roots,
        IReadOnlySet<SubjectId> declared,
        DotNetAnalysisContext context,
        AdapterIdentity adapter)
    {
        var pending = new Queue<SourceType>(roots.Select(type => Resolve(type, context)).OfType<SourceType>()
            .DistinctBy(type => type.Subject)
            .OrderBy(type => type.Subject.Value, StringComparer.Ordinal));
        var rootSubjects = pending.Select(type => type.Subject).ToHashSet();
        var fieldTypes = new FieldTypeContext(context, adapter, rootSubjects, declared);
        var visited = rootSubjects.ToHashSet();
        var facts = new List<GenerationFact>();
        var diagnostics = new List<GenerationDiagnostic>();
        while (pending.TryDequeue(out var owner))
        {
            foreach (var property in DotNetTypeShapes.PublicReadablePropertiesOf(owner.Symbol))
            {
                var field = ClassifyField(owner, property, fieldTypes, diagnostics);
                if (field is not null && visited.Add(field.Subject))
                {
                    EmitComposite(field, context, adapter, facts);
                    pending.Enqueue(field);
                }
            }
        }

        return new(
            [.. facts.OrderBy(fact => fact.Subject.Value, StringComparer.Ordinal).ThenBy(fact => fact.Id.Value, StringComparer.Ordinal)],
            [.. diagnostics.OrderBy(diagnostic => diagnostic.Subject!.Value, StringComparer.Ordinal)
                .ThenBy(diagnostic => diagnostic.Code, StringComparer.Ordinal)
                .ThenBy(diagnostic => diagnostic.Message, StringComparer.Ordinal)]);
    }

    static SourceType? ClassifyField(
        SourceType owner,
        IPropertySymbol property,
        FieldTypeContext context,
        List<GenerationDiagnostic> diagnostics)
    {
        if (DotNetTypeShapes.Unwrap(property.Type).Terminal is not INamedTypeSymbol terminal)
        {
            return null;
        }

        if (DotNetSubjectIds.MetadataName(terminal) == "System.TimeOnly")
        {
            diagnostics.Add(Unsupported(
                owner,
                property,
                context.Adapter,
                DotNetFieldTypeDiagnosticCodes.UnsupportedFieldType,
                "uses System.TimeOnly; Screenplay has no time-of-day primitive, so the member keeps the type name 'TimeOnly' without primitive semantics"));
            return null;
        }

        if (terminal.TypeKind == TypeKind.Enum || Resolve(terminal, context.Analysis) is not { } field)
        {
            return null;
        }

        if (context.Roots.Contains(field.Subject))
        {
            if (field.Subject != owner.Subject)
            {
                diagnostics.Add(Unsupported(
                    owner,
                    property,
                    context.Adapter,
                    DotNetFieldTypeDiagnosticCodes.ArtifactUsedAsFieldType,
                    $"uses artifact '{field.Symbol.Name}' as a field type; an artifact subject is not nominated as a composite value"));
            }

            return null;
        }

        if (context.Declared.Contains(field.Subject) || !IsAuthoredValueType(field))
        {
            return null;
        }

        if (field.Symbol.IsGenericType)
        {
            diagnostics.Add(Unsupported(
                owner,
                property,
                context.Adapter,
                DotNetFieldTypeDiagnosticCodes.UnsupportedFieldType,
                $"uses generic authored type '{field.Symbol.Name}', which Screenplay cannot represent as a composite value"));
            return null;
        }

        return field.Symbol.IsAbstract ? null : field;
    }

    static bool IsAuthoredValueType(SourceType field) =>
        field.Symbol.TypeKind is TypeKind.Class or TypeKind.Struct &&
        DotNetSource.AuthoredDeclarationsOf(field.Symbol, field.Project.AuthoredSyntaxTrees).Count > 0;

    static SourceType? Resolve(INamedTypeSymbol type, DotNetAnalysisContext context)
    {
        if (context.SubjectForType(type) is not { } subject)
        {
            return null;
        }

        var metadataName = DotNetSubjectIds.MetadataName(type);
        foreach (var project in context.Projects.Where(project => project.Compilation.Assembly.Identity.Equals(type.ContainingAssembly.Identity)))
        {
            if (project.Compilation.GetTypeByMetadataName(metadataName) is { } symbol &&
                SymbolEqualityComparer.Default.Equals(symbol.ContainingModule, project.Compilation.SourceModule) &&
                project.SubjectForType(symbol) == subject)
            {
                return new(symbol, subject, project);
            }
        }

        return null;
    }

    static void EmitComposite(SourceType field, DotNetAnalysisContext context, AdapterIdentity adapter, List<GenerationFact> facts)
    {
        var evidence = DotNetSource.EvidenceFor(field.Symbol, adapter, field.Project, EvidenceStrength.Exact);
        var key = new ArtifactKey { Subject = field.Subject, Kind = ArtifactKind.CompositeType };
        facts.Add(new ArtifactFact
        {
            Id = new FactId { Value = $"{adapter.Id}:composite-type:{field.Subject.Value}" },
            Subject = field.Subject,
            Evidence = evidence,
            Definition = new ArtifactDefinition { Key = key, Name = field.Symbol.Name, File = evidence.Source?.Path }
        });
        facts.AddRange(DotNetTypeUseFacts.Emit(field.Symbol, key, context, evidence));
    }

    static GenerationDiagnostic Unsupported(
        SourceType owner,
        IPropertySymbol property,
        AdapterIdentity adapter,
        string code,
        string explanation) => new()
        {
            Code = code,
            Severity = GenerationDiagnosticSeverity.Warning,
            Outcome = GenerationDiagnosticOutcome.Unsupported,
            Subject = owner.Subject,
            Source = DotNetSource.EvidenceFor(property, adapter, owner.Project, EvidenceStrength.Exact).Source,
            Message = $"Member '{property.Name}' of '{owner.Symbol.Name}' {explanation}"
        };

    sealed record FieldTypeContext(
        DotNetAnalysisContext Analysis,
        AdapterIdentity Adapter,
        IReadOnlySet<SubjectId> Roots,
        IReadOnlySet<SubjectId> Declared);

    sealed record SourceType(INamedTypeSymbol Symbol, SubjectId Subject, DotNetProjectCompilation Project);
}
