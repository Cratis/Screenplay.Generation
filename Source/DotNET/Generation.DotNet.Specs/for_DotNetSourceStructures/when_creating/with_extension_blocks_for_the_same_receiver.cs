// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.for_DotNetSourceStructures.when_creating;

public class with_extension_blocks_for_the_same_receiver : given.a_compilation
{
    const string Path = "Source/Accounts/AccountExtensions.cs";

    DotNetProjectCompilation _project = null!;
    DotNetSourceStructureSnapshot _snapshot = null!;

    void Establish()
    {
        var compilation = CompilationFrom(new SourceFile(
            $"/checkout/{Path}",
            """
            namespace Banking.Accounts;

            public static class AccountExtensions
            {
                extension<T>(System.Collections.Generic.List<T> accounts)
                {
                    public int First() => 1;
                }

                extension<T>(System.Collections.Generic.List<T> accounts)
                {
                    public int Second() => 2;
                }
            }
            """));
        var tree = compilation.SyntaxTrees.Single();
        _project = new()
        {
            Name = "Banking",
            Compilation = compilation,
            SourceContext = DotNetSourcePaths.Create(
                "apps/banking",
                new DotNetSourcePathPolicy
                {
                    DisplayRoot = DotNetSourceDisplayRoot.Project,
                    CasePolicy = DotNetSourcePathCasePolicy.Ordinal
                },
                [
                    new DotNetSourceDocument
                    {
                        SyntaxTree = tree,
                        ProjectRelativePath = Path,
                        WorkspaceRelativePath = $"apps/banking/{Path}"
                    }
                ]),
            AuthoredSyntaxTrees = new HashSet<SyntaxTree> { tree }
        };
    }

    void Because() => _snapshot = DotNetSourceStructures.Create(new DotNetAnalysisContext([_project]));

    [Fact] void should_succeed() => _snapshot.IsSuccess.ShouldBeTrue();
    [Fact] void should_keep_only_the_containing_class() => _snapshot.Structures.Single().Subject.ShouldEqual(
        _project.SubjectForType(_project.Compilation.GetTypeByMetadataName("Banking.Accounts.AccountExtensions")!));
}
