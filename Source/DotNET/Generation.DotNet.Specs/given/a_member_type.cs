// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.given;

public class a_member_type : a_compilation
{
    protected TypeUseDefinition _type = null!;
    protected bool _ended;

    /// <summary>Walks the type of the only member of 'Shapes.Holder' under its own time limit.</summary>
    protected void Walk(string memberType, string declarations)
    {
        var compilation = CompilationFrom(new SourceFile(
            "/workspace/Shapes/Holder.cs",
            $$"""
            using System.Collections.Generic;
            namespace Shapes;
            public sealed record Holder({{memberType}} Value);
            {{declarations}}
            """));
        var context = new DotNetAnalysisContext([new() { Name = "Shapes", Compilation = compilation, SourceRoot = "/workspace/Shapes", AuthoredSyntaxTrees = compilation.SyntaxTrees.ToHashSet() }]);
        var type = TypeNamed(compilation, "Shapes.Holder").GetMembers("Value").OfType<IPropertySymbol>().Single().Type;
        _ended = a_time_limit.Ends(() => _type = DotNetTypeShapes.TypeUseFor(type, context));
    }

    protected void WalkDoublingChain(int length, string terminal)
    {
        var declarations = Enumerable.Range(0, length).Select(index =>
        {
            var next = index == length - 1 ? "End" : $"D{index + 1}";
            return $"public sealed class D{index}<T, U> : List<{next}<Pair<T, T>, Pair<U, U>>>;";
        });
        Walk("List<D0<int, string>>", string.Join('\n', ["public sealed class Pair<T, U>;", .. declarations, terminal]));
    }

    protected static string Nested(string outer, string closing, int depth) =>
        string.Concat(Enumerable.Repeat(outer, depth)) + "int" + string.Concat(Enumerable.Repeat(closing, depth));
}
