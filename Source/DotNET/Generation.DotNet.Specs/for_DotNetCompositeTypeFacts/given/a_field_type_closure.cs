// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.for_DotNetCompositeTypeFacts.given;

public class a_field_type_closure : DotNet.given.a_compilation
{
    protected static readonly AdapterIdentity Adapter = new() { Id = "example", Version = "1.0.0" };

    protected static DotNetProjectCompilation ProjectWith(string source) => ProjectWith(
        new SourceFile("/workspace/Shapes/Fields.cs", source));

    protected static DotNetProjectCompilation ProjectWith(params SourceFile[] sources)
    {
        var compilation = CompilationFrom(sources);
        return new()
        {
            Name = "Shapes",
            Compilation = compilation,
            SourceRoot = "/workspace/Shapes",
            AuthoredSyntaxTrees = compilation.SyntaxTrees.ToHashSet()
        };
    }

    protected static INamedTypeSymbol TypeIn(DotNetProjectCompilation project, string name) => TypeNamed(project.Compilation, $"Shapes.{name}");

    protected static KeyValuePair<INamedTypeSymbol, ArtifactKey> Root(DotNetProjectCompilation project, string name, ArtifactKind kind)
    {
        var symbol = TypeIn(project, name);
        return new(symbol, new() { Subject = project.SubjectForType(symbol), Kind = kind });
    }

    protected static AdapterContribution WithMembers(
        IEnumerable<KeyValuePair<INamedTypeSymbol, ArtifactKey>> roots,
        DotNetAnalysisContext context) => new()
    {
        Adapter = Adapter,
        Facts = [.. roots.SelectMany(root => DotNetTypeUseFacts.Emit(root.Key, root.Value, context, new() { Adapter = Adapter, Strength = EvidenceStrength.Exact }))]
    };

    protected static DotNetCompositeTypeClosure Emit(
        DotNetProjectCompilation project,
        IReadOnlySet<SubjectId> declared,
        params string[] roots) => DotNetCompositeTypeFacts.Emit(
        [.. roots.Select(name => TypeIn(project, name))], declared, new DotNetAnalysisContext([project]), Adapter);

    protected static DotNetCompositeTypeClosure Emit(DotNetProjectCompilation project, params string[] roots) =>
        Emit(project, new HashSet<SubjectId>(), roots);

    protected static GenerationFact[] EmitEvent(
        KeyValuePair<INamedTypeSymbol, ArtifactKey> root,
        DotNetProjectCompilation project,
        DotNetAnalysisContext context,
        DotNetMemberSurfaceScope scope = DotNetMemberSurfaceScope.Declared)
    {
        var (type, artifact) = root;
        var evidence = DotNetSource.EvidenceFor(type, Adapter, project, EvidenceStrength.Exact);
        return
        [
            new ArtifactDeclarationFact
            {
                Id = new() { Value = $"example:{type.Name}:declaration" },
                Subject = artifact.Subject,
                Evidence = evidence,
                Definition = new() { Artifact = artifact, Name = type.Name }
            },
            new ArtifactPlacementFact
            {
                Id = new() { Value = $"example:{type.Name}:placement" },
                Subject = artifact.Subject,
                Evidence = evidence,
                Artifact = artifact,
                Placement = new() { Module = "Shapes", Slice = "Trip", SliceKind = GenerationSliceKind.StateChange }
            },
            .. DotNetTypeUseFacts.EmitWithSurface(type, artifact, context, evidence, scope)
        ];
    }
}
