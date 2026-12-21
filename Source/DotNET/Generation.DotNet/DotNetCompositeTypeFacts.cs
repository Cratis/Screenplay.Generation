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
    /// Emits the declaration closure of an adapter's admitted artifact types without nominating enums or artifacts as values.
    /// </summary>
    /// <remarks>Use the overload with exact artifact keys to declare artifact subjects used as field types.</remarks>
    /// <param name="roots">The exact admitted artifact types.</param>
    /// <param name="declared">The subjects already nominated as concepts or enums.</param>
    /// <param name="context">The analyzed projects establishing authored origin and exact type subjects.</param>
    /// <param name="adapter">The adapter producing the facts and diagnostics.</param>
    /// <returns>The canonically ordered declarations, member facts, and unsupported field-type diagnostics.</returns>
    public static DotNetCompositeTypeClosure Emit(
        IReadOnlyList<INamedTypeSymbol> roots,
        IReadOnlySet<SubjectId> declared,
        DotNetAnalysisContext context,
        AdapterIdentity adapter) => EmitClosure(roots, declared, new(context, adapter));

    /// <summary>
    /// Emits the declaration closure of an adapter's admitted artifacts, including same-name composite declarations for artifacts used as values.
    /// </summary>
    /// <param name="roots">Each admitted artifact's source symbol and exact artifact key, including its role and scope.</param>
    /// <param name="declared">The subjects already nominated as concepts or enums.</param>
    /// <param name="context">The analyzed projects establishing authored origin and exact type subjects.</param>
    /// <param name="adapter">The adapter producing the facts and diagnostics.</param>
    /// <returns>The canonically ordered declarations, member facts, bindings, and unsupported field-type diagnostics.</returns>
    public static DotNetCompositeTypeClosure Emit(
        IReadOnlyList<KeyValuePair<INamedTypeSymbol, ArtifactKey>> roots,
        IReadOnlySet<SubjectId> declared,
        DotNetAnalysisContext context,
        AdapterIdentity adapter) => EmitClosure(
        [.. roots.Select(root => root.Key)],
        declared,
        new(context, adapter, roots.ToLookup(root => context.SubjectForType(root.Key), root => root.Value)));

    static DotNetCompositeTypeClosure EmitClosure(
        IReadOnlyList<INamedTypeSymbol> roots,
        IReadOnlySet<SubjectId> declared,
        ClosureContext context)
    {
        var pending = new Queue<SourceType>(roots.Select(type => Resolve(type, context.Analysis)).OfType<SourceType>()
            .DistinctBy(type => type.Subject)
            .OrderBy(type => type.Subject.Value, StringComparer.Ordinal));
        var rootSubjects = pending.Select(type => type.Subject).ToHashSet();
        var diagnostics = new List<GenerationDiagnostic>();
        var fieldTypes = new FieldTypeContext(context.Analysis, context.Adapter, rootSubjects, declared, diagnostics, context.RootKeys is not null);
        var emitted = new HashSet<SubjectId>();
        var rootUses = new List<RootTypeUse>();
        var facts = new List<GenerationFact>();
        while (pending.TryDequeue(out var owner))
        {
            foreach (var (property, field) in CompositeFields(owner, fieldTypes))
            {
                var isRoot = rootSubjects.Contains(field.Subject);
                if (isRoot)
                {
                    rootUses.Add(new(owner, property, CompositeKey(field.Subject)));
                }

                if (field.Subject == owner.Subject || !emitted.Add(field.Subject))
                {
                    continue;
                }

                EmitComposite(field, context, facts);
                if (!isRoot)
                {
                    pending.Enqueue(field);
                }
            }
        }

        facts.AddRange(EmitRootBindings(rootUses, emitted, context));

        return new(
            [.. facts.OrderBy(fact => fact.Subject.Value, StringComparer.Ordinal).ThenBy(fact => fact.Id.Value, StringComparer.Ordinal)],
            [.. diagnostics.OrderBy(diagnostic => diagnostic.Subject!.Value, StringComparer.Ordinal)
                .ThenBy(diagnostic => diagnostic.Code, StringComparer.Ordinal)
                .ThenBy(diagnostic => diagnostic.Message, StringComparer.Ordinal)]);
    }

    static IEnumerable<(IPropertySymbol Property, SourceType Field)> CompositeFields(
        SourceType owner,
        FieldTypeContext context)
    {
        foreach (var property in DotNetTypeShapes.PublicReadablePropertiesOf(owner.Symbol))
        {
            if (ClassifyField(owner, property, context) is { } field)
            {
                yield return (property, field);
            }
        }
    }

    static SourceType? ClassifyField(
        SourceType owner,
        IPropertySymbol property,
        FieldTypeContext context)
    {
        if (DotNetTypeShapes.Unwrap(property.Type).Terminal is not INamedTypeSymbol terminal)
        {
            return null;
        }

        if (DotNetSubjectIds.MetadataName(terminal) == "System.TimeOnly")
        {
            context.Diagnostics.Add(Unsupported(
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

        if (!context.BindRoots && context.Roots.Contains(field.Subject))
        {
            ReportLegacyRootUse(owner, property, field, context);
            return null;
        }

        if (context.Declared.Contains(field.Subject) || !IsAuthoredValueType(field))
        {
            return null;
        }

        return CheckCompositeShape(owner, property, field, context);
    }

    static void ReportLegacyRootUse(SourceType owner, IPropertySymbol property, SourceType field, FieldTypeContext context)
    {
        if (field.Subject != owner.Subject)
        {
            context.Diagnostics.Add(Unsupported(
                owner,
                property,
                context.Adapter,
                DotNetFieldTypeDiagnosticCodes.ArtifactUsedAsFieldType,
                $"uses artifact '{field.Symbol.Name}' as a field type; an artifact subject is not nominated as a composite value"));
        }
    }

    static SourceType? CheckCompositeShape(SourceType owner, IPropertySymbol property, SourceType field, FieldTypeContext context)
    {
        if (!field.Symbol.IsGenericType)
        {
            return field.Symbol.IsAbstract ? null : field;
        }

        if (field.Subject != owner.Subject || !context.Roots.Contains(field.Subject))
        {
            context.Diagnostics.Add(Unsupported(
                owner,
                property,
                context.Adapter,
                DotNetFieldTypeDiagnosticCodes.UnsupportedFieldType,
                $"uses generic authored type '{field.Symbol.Name}', which Screenplay cannot represent as a composite value"));
        }

        return null;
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

    static ArtifactKey CompositeKey(SubjectId subject) => new() { Subject = subject, Kind = ArtifactKind.CompositeType };

    static IEnumerable<TypeUseBindingFact> EmitRootBindings(
        List<RootTypeUse> uses,
        HashSet<SubjectId> emitted,
        ClosureContext context)
    {
        if (context.RootKeys is not { } rootKeys)
        {
            yield break;
        }

        // A root's members may also belong to a composite nominated later in the walk.
        foreach (var use in uses.Where(use => emitted.Contains(use.Target.Subject)))
        {
            var owner = use.Owner;
            var keys = rootKeys[owner.Subject];
            if (emitted.Contains(owner.Subject))
            {
                keys = keys.Append(CompositeKey(owner.Subject));
            }

            var evidence = DotNetSource.EvidenceFor(use.Property, context.Adapter, owner.Project, EvidenceStrength.Exact);
            foreach (var key in keys.Distinct())
            {
                yield return Bind(use, key, evidence);
            }
        }
    }

    static TypeUseBindingFact Bind(RootTypeUse use, ArtifactKey owner, Evidence evidence)
    {
        var member = new ArtifactMemberKey { Artifact = owner, Name = DotNetTypeShapes.PropertyName(use.Property.Name) };
        return new()
        {
            Id = DotNetTypeUseFacts.FactIdFor(evidence.Adapter.Id, "type-use-binding", member, use.Property.Name),
            Subject = owner.Subject,
            Evidence = evidence,
            Definition = new() { Member = member, Target = use.Target }
        };
    }

    static void EmitComposite(SourceType field, ClosureContext context, List<GenerationFact> facts)
    {
        var evidence = DotNetSource.EvidenceFor(field.Symbol, context.Adapter, field.Project, EvidenceStrength.Exact);
        var key = CompositeKey(field.Subject);
        facts.Add(new ArtifactFact
        {
            Id = new FactId { Value = $"{context.Adapter.Id}:composite-type:{field.Subject.Value}" },
            Subject = field.Subject,
            Evidence = evidence,
            Definition = new ArtifactDefinition { Key = key, Name = field.Symbol.Name, File = evidence.Source?.Path }
        });
        facts.AddRange(DotNetTypeUseFacts.Emit(field.Symbol, key, context.Analysis, evidence));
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
        IReadOnlySet<SubjectId> Declared,
        List<GenerationDiagnostic> Diagnostics,
        bool BindRoots);

    sealed record ClosureContext(DotNetAnalysisContext Analysis, AdapterIdentity Adapter, ILookup<SubjectId?, ArtifactKey>? RootKeys = null);

    sealed record RootTypeUse(SourceType Owner, IPropertySymbol Property, ArtifactKey Target);

    sealed record SourceType(INamedTypeSymbol Symbol, SubjectId Subject, DotNetProjectCompilation Project);
}
