// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.for_DotNetTypeShapes;

public class when_a_finite_chain_doubles_a_collection_layer : given.a_member_type
{
    void Because() => Walk(
        "List<D8<int>>",
        "public sealed class D0<T> : List<T>;\n" + string.Join('\n', Enumerable.Range(1, 8).Select(index =>
            $"public sealed class D{index}<T> : List<D{index - 1}<D{index - 1}<T>>>;")));

    [Fact] void should_end_the_walk() => _ended.ShouldBeTrue();
    [Fact] void should_keep_every_layer() => _type.Shape.Count.ShouldEqual(513);
    [Fact] void should_reach_the_real_terminal() => _type.Name.ShouldEqual("Int");
}
