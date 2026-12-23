// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.Conformance.for_AdapterConformanceProject;

public class when_adding_robustness_sources_to_a_project_with_source_context : Specification
{
    DotNetProjectCompilation _original = null!;
    DotNetProjectCompilation _extended = null!;
    SyntaxTree _originalTree = null!;

    void Establish()
    {
        var options = new CSharpParseOptions(LanguageVersion.CSharp12, preprocessorSymbols: ["BANKING"]);
        _originalTree = CSharpSyntaxTree.ParseText("class Banking;", options, "/checkout/Banking/Model.cs");
        _original = new()
        {
            Name = "Banking",
            Compilation = CSharpCompilation.Create("Banking", [_originalTree]),
            AuthoredSyntaxTrees = new HashSet<SyntaxTree>([_originalTree]),
            SourceContext = DotNetSourcePaths.Create(
                "Banking",
                new() { DisplayRoot = DotNetSourceDisplayRoot.Workspace, CasePolicy = DotNetSourcePathCasePolicy.InvariantLowercase },
                [new() { SyntaxTree = _originalTree, ProjectRelativePath = "Model.cs", WorkspaceRelativePath = "Banking/Model.cs" }])
        };
    }

    void Because() => _extended = AdapterConformanceProject.WithRobustnessSources(_original);

    [Fact] void should_keep_the_original_workspace_location() =>
        DotNetSource.RangeForProject(_originalTree.GetRoot(TestContext.Current.CancellationToken).GetLocation(), _extended)!.Path.ShouldEqual("Banking/Model.cs");

    [Fact] void should_resolve_the_added_source_as_authored() =>
        DotNetSource.RangeForProject(UnresolvedTypeLocation(), _extended)!.FileIdentity!.Project.ShouldEqual("Banking");

    [Fact] void should_parse_the_added_sources_with_the_projects_options() =>
        UnresolvedTypeLocation().SourceTree!.Options.ShouldEqual(_originalTree.Options);

    Location UnresolvedTypeLocation() => _extended.Compilation.GetDiagnostics()
        .First(diagnostic => diagnostic.Id == "CS0246" && diagnostic.Location.SourceTree != _originalTree).Location;
}
