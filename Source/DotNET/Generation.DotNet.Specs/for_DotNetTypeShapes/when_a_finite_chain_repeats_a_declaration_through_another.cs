// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.for_DotNetTypeShapes;

public class when_a_finite_chain_repeats_a_declaration_through_another : given.a_member_type
{
    const int Depth = 70;

    void Because() => Walk(Nested("A<", ">", Depth), "public sealed class A<T> : List<B<T>>; public sealed class B<T> : List<T>;");

    [Fact] void should_end_the_walk() => _ended.ShouldBeTrue();
    [Fact] void should_keep_every_layer() => _type.Shape.Count.ShouldEqual((Depth * 2) + 1);
    [Fact] void should_reach_the_real_terminal() => _type.Name.ShouldEqual("Int");
}
