// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.for_DotNetTypeShapes;

public class when_a_doubling_chain_ends_in_a_named_type : given.a_member_type
{
    void Because() => WalkDoublingChain(20, "public sealed class End<T, U>;");

    [Fact] void should_end_the_walk() => _ended.ShouldBeTrue();
    [Fact] void should_reach_the_named_type() => _type.Name.ShouldEqual("End");
}
