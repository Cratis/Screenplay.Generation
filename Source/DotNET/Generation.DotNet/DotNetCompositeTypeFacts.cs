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
    /// <remarks>Use <see cref="EmitForArtifacts"/> to declare artifact subjects used as field types.</remarks>
    /// <param name="roots">The exact admitted artifact types.</param>
    /// <param name="declared">The subjects already nominated as concepts or enums.</param>
    /// <param name="context">The analyzed projects establishing authored origin and exact type subjects.</param>
    /// <param name="adapter">The adapter producing the facts and diagnostics.</param>
    /// <returns>The canonically ordered declarations, member facts, and unsupported field-type diagnostics.</returns>
    public static DotNetCompositeTypeClosure Emit(
        IReadOnlyList<INamedTypeSymbol> roots,
        IReadOnlySet<SubjectId> declared,
        DotNetAnalysisContext context,
        AdapterIdentity adapter) => EmitClosure(ResolveRoots(roots, context), declared, new(context, adapter));

    /// <summary>
    /// Emits the declaration closure of an adapter's admitted artifacts, including same-name composite declarations for artifacts used as values.
    /// </summary>
    /// <param name="roots">Each admitted artifact's source symbol and exact artifact key, including its role and scope.</param>
    /// <param name="declared">The subjects already nominated as concepts or enums.</param>
    /// <param name="context">The analyzed projects establishing authored origin and exact type subjects.</param>
    /// <param name="contribution">The complete contribution before adding the closure, including the effective member facts for the selected surfaces.</param>
    /// <returns>The canonically ordered declarations, member facts, bindings, and unsupported field-type diagnostics.</returns>
    public static DotNetCompositeTypeClosure EmitForArtifacts(
        IReadOnlyList<KeyValuePair<INamedTypeSymbol, ArtifactKey>> roots,
        IReadOnlySet<SubjectId> declared,
        DotNetAnalysisContext context,
        AdapterContribution contribution)
    {
        var sourceTypes = ResolveRoots(roots.Select(root => root.Key), context);
        var artifactFields = new DotNetArtifactFieldUses(roots, context, contribution);
        return EmitClosure(sourceTypes, declared, new(context, contribution.Adapter, artifactFields));
    }

    static SourceType[] ResolveRoots(IEnumerable<INamedTypeSymbol> roots, DotNetAnalysisContext context) =>
    [
        .. roots.Select(type => Resolve(type, context)).OfType<SourceType>()
            .DistinctBy(type => type.Subject)
            .OrderBy(type => type.Subject.Value, StringComparer.Ordinal)
    ];

    static DotNetCompositeTypeClosure EmitClosure(
        SourceType[] roots,
        IReadOnlySet<SubjectId> declared,
        ClosureContext context)
    {
        var pending = new Queue<SourceType>(roots);
        var rootSubjects = roots.Select(type => type.Subject).ToHashSet();
        var diagnostics = new List<GenerationDiagnostic>();
        var rootUseDiagnostics = new List<RootUseDiagnostic>();
        var fieldTypes = new FieldTypeContext(context.Analysis, context.Adapter, rootSubjects, declared, diagnostics, rootUseDiagnostics);
        var emitted = new HashSet<SubjectId>();
        var facts = new List<GenerationFact>();
        while (pending.TryDequeue(out var owner))
        {
            foreach (var field in CompositeFields(owner, fieldTypes))
            {
                if (field.Subject != owner.Subject && emitted.Add(field.Subject))
                {
                    facts.AddRange(EmitComposite(field, context.Analysis, context.Adapter));
                    pending.Enqueue(field);
                }
            }
        }

        var dualRoles = context.ArtifactFields is { } artifactFields
            ? EmitDualRoles(roots, new(facts, fieldTypes, artifactFields))
            : [];
        diagnostics.AddRange(rootUseDiagnostics.Where(use => !dualRoles.Contains(use.Target)).Select(use => use.Diagnostic));

        return new(
            [.. facts.OrderBy(fact => fact.Subject.Value, StringComparer.Ordinal).ThenBy(fact => fact.Id.Value, StringComparer.Ordinal)],
            [.. diagnostics.OrderBy(diagnostic => diagnostic.Subject!.Value, StringComparer.Ordinal)
                .ThenBy(diagnostic => diagnostic.Code, StringComparer.Ordinal)
                .ThenBy(diagnostic => diagnostic.Message, StringComparer.Ordinal)]);
    }

    static IEnumerable<SourceType> CompositeFields(
        SourceType owner,
        FieldTypeContext context)
    {
        foreach (var property in CompositePropertiesOf(owner.Symbol, context.Analysis))
        {
            if (ClassifyField(owner, property, context) is { } field)
            {
                yield return field;
            }
        }
    }

    static IReadOnlyList<IPropertySymbol> CompositePropertiesOf(INamedTypeSymbol type, DotNetAnalysisContext context)
    {
        // Keep the existing declared surface, applying the artifact origin policy only to base members.
        var declared = DotNetTypeShapes.PublicReadablePropertiesOf(type);
        if (type.BaseType is not { SpecialType: not SpecialType.System_Object } baseType)
        {
            return declared;
        }

        var declaredNames = declared.Select(property => property.Name).ToHashSet(StringComparer.Ordinal);
        return
        [
            .. declared,
            .. DotNetEffectiveProperties.Of(baseType, context, DotNetMemberSurfaceScope.Inherited)
                .Where(property => !declaredNames.Contains(property.Name))
        ];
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

        if (context.Roots.Contains(field.Subject))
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
            context.RootUseDiagnostics.Add(new(field.Subject, Unsupported(
                owner,
                property,
                context.Adapter,
                DotNetFieldTypeDiagnosticCodes.ArtifactUsedAsFieldType,
                $"uses artifact '{field.Symbol.Name}' as a field type; an artifact subject is not nominated as a composite value")));
        }
    }

    static SourceType? CheckCompositeShape(SourceType owner, IPropertySymbol property, SourceType field, FieldTypeContext context)
    {
        if (!field.Symbol.IsGenericType)
        {
            return field.Symbol.IsAbstract ? null : field;
        }

        context.Diagnostics.Add(Unsupported(owner, property, context.Adapter, DotNetFieldTypeDiagnosticCodes.UnsupportedFieldType, GenericUseExplanation(field)));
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

    static HashSet<SubjectId> EmitDualRoles(SourceType[] roots, DualRoleEmission emission)
    {
        var bySubject = roots.Where(root => CanDeclareDualRole(root, emission)).ToDictionary(root => root.Subject);

        // Use the member surfaces the adapter actually emitted. Its declared and inherited surfaces
        // need not contain the same properties. Closure-generated composite members are also exact.
        var pending = new Queue<DotNetArtifactFieldUses.MemberUse>(emission.Observations.InitialUses
            .Concat(DotNetArtifactFieldUses.UsesOf(emission.Facts))
            .OrderBy(use => use.Fact.Id.Value, StringComparer.Ordinal)
            .DistinctBy(use => (use.Member, use.Subject)));
        var emitted = new HashSet<SubjectId>();
        var uses = new List<DotNetArtifactFieldUses.MemberUse>();
        while (pending.TryDequeue(out var use))
        {
            if (!bySubject.TryGetValue(use.Subject, out var field))
            {
                continue;
            }

            uses.Add(use);
            if (emission.Observations.SourceSubject(use.Member.Artifact) != use.Subject && emitted.Add(use.Subject))
            {
                EnqueueComposite(field, emission, pending);
            }
        }

        emission.Facts.AddRange(emission.Observations.BindingsFor(uses, emitted));
        return emitted;
    }

    static void EnqueueComposite(SourceType field, DualRoleEmission emission, Queue<DotNetArtifactFieldUses.MemberUse> pending)
    {
        var composite = EmitComposite(field, emission.Context.Analysis, emission.Context.Adapter);
        emission.Facts.AddRange(composite);
        foreach (var nestedUse in DotNetArtifactFieldUses.UsesOf(composite))
        {
            pending.Enqueue(nestedUse);
        }
    }

    static bool CanDeclareDualRole(SourceType field, DualRoleEmission emission) =>
        !field.Symbol.IsAbstract && !field.Symbol.IsGenericType && IsAuthoredValueType(field) &&
        !emission.Context.Declared.Contains(field.Subject) && !emission.Observations.IsBlocked(field.Subject);

    static string GenericUseExplanation(SourceType field) =>
        $"uses generic authored type '{field.Symbol.Name}', which Screenplay cannot represent as a composite value";

    static GenerationFact[] EmitComposite(SourceType field, DotNetAnalysisContext context, AdapterIdentity adapter)
    {
        var evidence = DotNetSource.EvidenceFor(field.Symbol, adapter, field.Project, EvidenceStrength.Exact);
        var key = CompositeKey(field.Subject);
        return
        [
            new ArtifactFact
            {
                Id = new FactId { Value = $"{adapter.Id}:composite-type:{field.Subject.Value}" },
                Subject = field.Subject,
                Evidence = evidence,
                Definition = new ArtifactDefinition { Key = key, Name = field.Symbol.Name, File = evidence.Source?.Path },
                YieldsToConcept = true
            },
            .. DotNetTypeUseFacts.EmitProperties(CompositePropertiesOf(field.Symbol, context), key, context, evidence, roleFor: null)
        ];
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
        List<RootUseDiagnostic> RootUseDiagnostics);

    sealed record RootUseDiagnostic(SubjectId Target, GenerationDiagnostic Diagnostic);

    sealed record ClosureContext(DotNetAnalysisContext Analysis, AdapterIdentity Adapter, DotNetArtifactFieldUses? ArtifactFields = null);

    sealed record DualRoleEmission(List<GenerationFact> Facts, FieldTypeContext Context, DotNetArtifactFieldUses Observations);

    sealed record SourceType(INamedTypeSymbol Symbol, SubjectId Subject, DotNetProjectCompilation Project);
}
