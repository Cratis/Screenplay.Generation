// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.for_DotNetEnumConceptFacts;

public class when_refusing_unrepresentable_enums : given.an_enum_application
{
    static readonly string[] _declarations =
    [
        "[System.Flags] public enum Priority { First = 1, Second = 2, Third = 4 }",
        "public enum Priority { }",
        "public enum Priority { High, high }",
        "public enum Priority { Élevée, Normal }",
        "public enum Priority { File, Validate }",
        "public enum Priority : long { First = long.MinValue, Second = -1, Third = 0 }",
        "public enum Priority : ulong { First = 0, Second = 1, Third = ulong.MaxValue }",
        "public enum Priority { First = 0, Second = 0, Third = 1 }",
        "public enum Priority { First = Missing, Second, Third }"
    ];
    AdapterContribution[] _contributions;
    GeneratedScreenplayDefinition[] _generated;

    void Because()
    {
        _contributions = [.. _declarations.Select(declaration => Nominate(ProjectWith(declaration)))];
        _generated = [.. _contributions.Select(Generate)];
    }

    [Theory]
    [InlineData(0, DotNetEnumDiagnosticCodes.FlagsEnumOmitted)]
    [InlineData(1, DotNetEnumDiagnosticCodes.EnumValuesUnsupported)]
    [InlineData(2, DotNetEnumDiagnosticCodes.EnumValuesUnsupported)]
    [InlineData(3, DotNetEnumDiagnosticCodes.EnumValuesUnsupported)]
    [InlineData(4, DotNetEnumDiagnosticCodes.EnumValuesUnsupported)]
    [InlineData(5, DotNetEnumDiagnosticCodes.EnumNumbersNotPreserved)]
    [InlineData(6, DotNetEnumDiagnosticCodes.EnumNumbersNotPreserved)]
    [InlineData(7, DotNetEnumDiagnosticCodes.EnumNumbersNotPreserved)]
    [InlineData(8, DotNetEnumDiagnosticCodes.EnumNumbersNotPreserved)]
    void should_refuse_with_one_located_unsupported_warning(int index, string code)
    {
        var diagnostic = _contributions[index].Diagnostics.Single();
        (diagnostic.Code, diagnostic.Severity, diagnostic.Outcome, diagnostic.Subject.Value, diagnostic.Source).ShouldEqual((
            code, GenerationDiagnosticSeverity.Warning, GenerationDiagnosticOutcome.Unsupported,
            "dotnet://Ordering/Ordering/Ordering.Priority", DeclarationRange(_declarations[index])));
    }

    [Fact] void should_not_contribute_any_enum_facts() => _contributions.All(contribution => contribution.Facts.Single() is ArtifactFact { Definition.Key.Kind: ArtifactKind.Command }).ShouldBeTrue();

    [Fact] void should_keep_the_consumer_with_a_plain_type() => _generated.All(result => result.IsSuccess &&
        result.Source.Contains("priority Priority", StringComparison.Ordinal) && !result.Source.Contains("concept Priority", StringComparison.Ordinal)).ShouldBeTrue();
}
