// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_GenerationFactDerivation;

public class when_the_activation_admits_a_different_library_or_visibility : given.validator_facts
{
    [Theory]
    [InlineData("other-library", "public")]
    [InlineData("fluentvalidation", "internal")]
    void should_not_derive_an_application(string library, string visibility) =>
        Applications(Derive(Declaration(), Applicability(), EntryPoint(), Activation(null, library, visibility))).ShouldBeEmpty();
}
