// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Cratis.Screenplay.Generation.DotNet.Conformance;

/// <summary>
/// Creates in-memory source projects for conformance fixtures without loading files or an MSBuild workspace.
/// </summary>
public static class AdapterConformanceProject
{
    /// <summary>
    /// Creates a C# library compilation with a stable source location for every supplied file.
    /// </summary>
    /// <param name="name">The logical name and source identity of the project.</param>
    /// <param name="sources">The source text keyed by portable, project-relative path. Every supplied file is treated as authored.</param>
    /// <param name="references">The platform and library metadata references needed by the source.</param>
    /// <returns>A project compilation that can be included in a fixture.</returns>
    public static DotNetProjectCompilation Create(
        string name,
        IReadOnlyDictionary<string, string> sources,
        IEnumerable<MetadataReference> references)
    {
        var documents = sources.OrderBy(source => source.Key, StringComparer.Ordinal).Select(source => new DotNetSourceDocument
        {
            SyntaxTree = CSharpSyntaxTree.ParseText(source.Value, path: source.Key),
            ProjectRelativePath = source.Key,
            WorkspaceRelativePath = source.Key
        }).ToArray();
        var trees = documents.Select(document => document.SyntaxTree).ToArray();
        return new()
        {
            Name = name,
            Compilation = CSharpCompilation.Create(name, trees, references, new(OutputKind.DynamicallyLinkedLibrary)),
            AuthoredSyntaxTrees = trees.ToHashSet(),
            SourceContext = DotNetSourcePaths.Create(
                name,
                new() { DisplayRoot = DotNetSourceDisplayRoot.Project, CasePolicy = DotNetSourcePathCasePolicy.Ordinal },
                documents)
        };
    }

    /// <summary>
    /// Adds difficult and deliberately invalid C# to a working fixture project. Keep the expected Screenplay unchanged.
    /// </summary>
    /// <param name="project">The C# project your adapter already handles. Apply this once and reserve the <c language="text">ConformanceRobustness/</c> source directory for the added files.</param>
    /// <returns>A new project that keeps the original trees and treats the added files as authored.</returns>
    public static DotNetProjectCompilation WithRobustnessSources(DotNetProjectCompilation project)
    {
        var options = project.Compilation.SyntaxTrees.FirstOrDefault()?.Options as CSharpParseOptions;
        var documents = RobustnessSources.Parse(options);
        var trees = documents.Select(document => document.SyntaxTree).ToArray();
        return project with
        {
            Compilation = project.Compilation.AddSyntaxTrees(trees),
            AuthoredSyntaxTrees = project.AuthoredSyntaxTrees.Concat(trees).ToHashSet(),
            SourceContext = project.SourceContext is { } context ? ExtendSourceContext(context, documents) : null
        };
    }

    static DotNetProjectSourceContext ExtendSourceContext(DotNetProjectSourceContext context, DotNetSourceDocument[] added)
    {
        var original = context.Files.Select(entry => new DotNetSourceDocument
        {
            SyntaxTree = entry.Key,
            ProjectRelativePath = entry.Value.ProjectRelativePath,
            WorkspaceRelativePath = entry.Value.DisplayPath
        });
        return DotNetSourcePaths.Create(context.ProjectIdentity, context.Policy, original.Concat(added));
    }
}
