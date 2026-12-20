// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.for_DotNetTypeShapes;

public class when_naming_a_time_only_type : given.a_compilation
{
    TypeReferenceDefinition _type;

    void Because() => _type = DotNetTypeShapes.TypeReferenceFor(TypeNamed(CompilationFrom(), "System.TimeOnly"));

    [Fact] void should_keep_the_time_only_name() => _type.Name.ShouldEqual("TimeOnly");
    [Theory]
    [InlineData("String")]
    [InlineData("DateTime")]
    [InlineData("Date")]
    void should_not_map_to_a_primitive(string primitive) => (_type.Name == primitive).ShouldBeFalse();
}
