// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using static Cratis.Screenplay.Generation.for_GenerationFactDerivation.when_closing_nested_field_types;

namespace Cratis.Screenplay.Generation.for_GenerationFactDerivation;

public class when_a_nested_field_type_has_no_declaration : given.a_derivation
{
    GenerationDerivationSnapshot _result;

    void Because() => _result = Derive([.. Closure().Where(_ => _.Subject != SubjectOf("Phone"))]);

    [Fact] void should_report_a_missing_type_use_target() => _result.Diagnostics
        .Where(_ => _.Code == GenerationDiagnosticCodes.MissingTypeUseTarget && _.Subject == SubjectOf("Contact"))
        .Single().Facts.Select(_ => _.Value).ShouldContain("application:phones-use");
    [Fact] void should_still_bind_the_declared_members() => _result.Facts.Select(_ => _.Fact).OfType<TypeUseBindingFact>()
        .Select(_ => _.Definition.Member.Name).Order(StringComparer.Ordinal).ShouldEqual(["address", "contact"]);
}
