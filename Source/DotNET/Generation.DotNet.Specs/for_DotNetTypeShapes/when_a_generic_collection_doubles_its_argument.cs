// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.for_DotNetTypeShapes;

public class when_a_generic_collection_doubles_its_argument : given.a_member_type
{
    void Because() => Walk("G<int>", "public sealed class G<T> : List<G<Dictionary<T, T>>>;");

    [Fact] void should_end_the_walk() => _ended.ShouldBeTrue();
    [Fact] void should_name_the_repeating_element() => _type.Shape.ShouldEqual(TypeUseShapeKind.Collection, TypeUseShapeKind.Named);
    [Fact] void should_name_the_authored_type() => _type.Name.ShouldEqual("G");
}
