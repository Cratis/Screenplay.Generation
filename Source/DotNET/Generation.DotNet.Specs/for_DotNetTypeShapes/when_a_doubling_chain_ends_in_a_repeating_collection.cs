// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.for_DotNetTypeShapes;

public class when_a_doubling_chain_ends_in_a_repeating_collection : given.a_member_type
{
    void Because() => WalkDoublingChain(25, "public sealed class End<T, U> : List<End<U, T>>;");

    [Fact] void should_end_the_walk() => _ended.ShouldBeTrue();
    [Fact] void should_leave_the_recursive_element_named() => _type.Shape.ShouldEqual(TypeUseShapeKind.Collection, TypeUseShapeKind.Named);
    [Fact] void should_name_the_authored_element() => _type.Name.ShouldEqual("D0");
}
