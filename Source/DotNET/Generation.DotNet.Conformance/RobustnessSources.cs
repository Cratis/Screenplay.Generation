// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Cratis.Screenplay.Generation.DotNet.Conformance;

static class RobustnessSources
{
    const string Directory = "ConformanceRobustness/";
    const string Namespace = "namespace Cratis.Screenplay.Generation.DotNet.Conformance.Robustness;\n\n";

    static readonly (string Name, string Source)[] _sources =
    [
        ("Empty.cs", string.Empty),
        ("Comments.cs", "// This document has no declarations."),
        ("Partial.cs", Namespace + "partial class Partial { public int Number; }"),
        ("Partial.More.cs", Namespace + "partial class Partial { public string? Text; }"),
        ("Unresolved.cs", Namespace + "[MissingAttribute] class Unresolved : MissingBase { }"),
        ("Malformed.cs", Namespace + "class Malformed { void Execute( }"),
        ("Inheritance.cs", Namespace + "class First : Second { } class Second : First { }"),
        ("Generics.cs", Namespace + "class Outer<T> { class Inner<TItem> { } }"),
        ("Duplicates.cs", Namespace + "class Duplicate { void Run() { } void Run() { } }"),
        ("FileLocal.cs", Namespace + "file sealed class Local { }")
    ];

    public static DotNetSourceDocument[] Parse(CSharpParseOptions? options) =>
        [.. _sources.Select(source => Parse(source.Name, source.Source, options))];

    static DotNetSourceDocument Parse(string name, string source, CSharpParseOptions? options)
    {
        var path = Directory + name;
        return new()
        {
            SyntaxTree = CSharpSyntaxTree.ParseText(source, options, path),
            ProjectRelativePath = path,
            WorkspaceRelativePath = path
        };
    }
}
