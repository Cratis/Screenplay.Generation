// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.for_DotNetEnumConceptFacts.given;

public class an_enum_application : DotNet.given.a_compilation
{
    protected static readonly AdapterIdentity Adapter = new() { Id = "cratis.critter-stack", Version = "1.0.0" };

    protected static DotNetProjectCompilation ProjectWith(string declaration, string propertyType = "Priority", bool authored = true, string enumPath = "Priority.cs") =>
        ProjectWith(authored,
            new SourceFile($"/workspace/Ordering/{enumPath}", $"namespace Ordering;\n{declaration}\npublic enum Unused {{ One, Two }}"),
            new SourceFile("/workspace/Ordering/PlaceOrder.cs", $"namespace Ordering; public sealed record PlaceOrder({propertyType} Priority);"));

    protected static DotNetProjectCompilation ProjectWith(bool authored, params SourceFile[] sources)
    {
        var compilation = CompilationFrom(sources).WithAssemblyName("Ordering");
        var trees = authored ? compilation.SyntaxTrees : compilation.SyntaxTrees.Skip(1);
        return new()
        {
            Name = "Ordering",
            Compilation = compilation,
            SourceRoot = "/workspace",
            AuthoredSyntaxTrees = trees.ToHashSet(),
            SourceContext = DotNetSourcePaths.Create(
                "Ordering/Ordering",
                new DotNetSourcePathPolicy { DisplayRoot = DotNetSourceDisplayRoot.Workspace, CasePolicy = DotNetSourcePathCasePolicy.Ordinal },
                [.. trees.Select(tree => new DotNetSourceDocument
                {
                    SyntaxTree = tree,
                    ProjectRelativePath = Path.GetRelativePath("/workspace/Ordering", tree.FilePath),
                    WorkspaceRelativePath = Path.GetRelativePath("/workspace", tree.FilePath)
                })])
        };
    }

    protected static ArtifactFact Command(DotNetProjectCompilation project) => Command(project, "PlaceOrder");

    protected static ArtifactFact Command(DotNetProjectCompilation project, string name)
    {
        var type = TypeNamed(project.Compilation, $"Ordering.{name}");
        var subject = project.SubjectForType(type);
        return new()
        {
            Id = new FactId { Value = $"command:{name}" },
            Subject = subject,
            Evidence = DotNetSource.EvidenceFor(type, Adapter, project, EvidenceStrength.Exact),
            Definition = new ArtifactDefinition
            {
                Key = new ArtifactKey { Subject = subject, Kind = ArtifactKind.Command },
                Name = type.Name,
                Properties = DotNetTypeShapes.PropertiesOf(type)
            }
        };
    }

    protected static AdapterContribution Nominate(DotNetProjectCompilation project, params GenerationFact[] facts) =>
        DotNetEnumConceptFacts.AddTo(new([project]), new() { Adapter = Adapter, Facts = facts.Length == 0 ? [Command(project)] : facts });

    protected static SourceRange DeclarationRange(string declaration, string path = "Priority.cs", int line = 2) => new()
    {
        Path = $"Ordering/{path}",
        FileIdentity = new SourceFileIdentity { Project = "Ordering/Ordering", Path = path },
        StartLine = line,
        StartColumn = 1,
        EndLine = line,
        EndColumn = declaration.Length + 1
    };

    protected static GeneratedScreenplayDefinition Generate(AdapterContribution contribution) => new ScreenplayDefinitionGenerator().Generate(
        [contribution with { Facts = [.. contribution.Facts, .. contribution.Facts.OfType<ArtifactFact>().Where(fact => fact.Definition.Key.Kind == ArtifactKind.Command).Select(Placement)] }],
        new ScreenplayGenerationOptions { Domain = "Ordering" });

    static ArtifactPlacementFact Placement(ArtifactFact artifact) => new()
    {
        Id = new FactId { Value = $"{artifact.Id.Value}:placement" },
        Subject = artifact.Subject,
        Evidence = artifact.Evidence,
        Artifact = artifact.Definition.Key,
        Placement = new ArtifactPlacement
        {
            Module = "Ordering",
            Slice = artifact.Definition.Name,
            SliceKind = GenerationSliceKind.StateChange
        }
    };
}
