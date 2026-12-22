// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.for_DotNetTypeUseCompatibility;

public class when_creating_a_legacy_jagged_array_member_for_an_array_of_an_unbounded_type : DotNet.given.a_compilation
{
    bool[] _results;
    bool _completed;

    void Because()
    {
        var compilation = CompilationFrom(new SourceFile(
            "/workspace/Ordering/Recursive.cs",
            """
            namespace Ordering;
            public sealed class Recursive : System.Collections.Generic.List<Recursive>;
            public sealed class Growing<T> : System.Collections.Generic.List<Growing<Growing<T>>>;
            public sealed record Holder(Recursive[][] Cyclic, Growing<int>[][] Expanding);
            """));
        var context = new DotNetAnalysisContext([new() { Name = "Ordering", Compilation = compilation, SourceRoot = "/workspace", AuthoredSyntaxTrees = compilation.SyntaxTrees.ToHashSet() }]);
        var member = new ArtifactMemberKey { Artifact = new() { Subject = new() { Value = "event:holder" }, Kind = ArtifactKind.Event }, Name = "value" };
        var types = TypeNamed(compilation, "Ordering.Holder").GetMembers().OfType<IPropertySymbol>()
            .Where(property => property.DeclaredAccessibility == Accessibility.Public)
            .Select(property => property.Type)
            .ToArray();

        // A walk that never ends must fail this spec instead of hanging the run.
        var walk = Task.Run(() => _results = [.. types.Select(type => DotNetTypeUseCompatibility.TryCreateLegacyJaggedArrayMember(type, context, member, out _))]);
        _completed = walk.Wait(TimeSpan.FromSeconds(5));
    }

    [Fact] void should_end_the_walk() => _completed.ShouldBeTrue();
    [Fact] void should_not_create_a_view_for_either() => _results.ShouldEqual(false, false);
}
