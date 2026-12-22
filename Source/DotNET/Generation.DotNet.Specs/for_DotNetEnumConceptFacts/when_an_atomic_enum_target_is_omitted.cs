// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.for_DotNetEnumConceptFacts;

public class when_an_atomic_enum_target_is_omitted : given.an_atomic_enum_application
{
    const string Flags = "[System.Flags] public enum Priority { High = 1, Low = 2 }";
    const string Aliases = "public enum Priority { Normal = 1, AlsoNormal = 1 }";
    readonly Dictionary<(string Diagnostic, bool OptionalElementsOnly), (AdapterContribution Contribution, GeneratedScreenplayDefinition Generated)> _results = [];

    void Because()
    {
        Observe(Flags, registered: false);
        Observe(Aliases, registered: true);
        Observe(Aliases, registered: true, optionalElementsOnly: true);
    }

    [Theory]
    [InlineData(DotNetEnumDiagnosticCodes.FlagsEnumOmitted, false)]
    [InlineData(DotNetEnumDiagnosticCodes.EnumNumbersNotPreserved, false)]
    [InlineData(DotNetEnumDiagnosticCodes.EnumNumbersNotPreserved, true)]
    void should_omit_the_target_once_per_exact_member_use(string diagnostic, bool optionalElementsOnly)
    {
        var contribution = _results[(diagnostic, optionalElementsOnly)].Contribution;
        contribution.Facts.OfType<TypeUseTargetOmittedFact>().Select(fact => fact.Definition.Member.Name)
            .ShouldContainOnly(optionalElementsOnly ? ["elements"] : ["primary", "secondary", "optional", "elements"]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    void should_not_retain_the_registered_enum_with_unrepresentable_numbering(bool optionalElementsOnly) =>
        _results[(DotNetEnumDiagnosticCodes.EnumNumbersNotPreserved, optionalElementsOnly)].Contribution.Facts
            .OfType<ArtifactDeclarationFact>().Any(fact => fact.Definition.Artifact.Kind == ArtifactKind.Concept).ShouldBeFalse();

    [Theory]
    [InlineData(DotNetEnumDiagnosticCodes.FlagsEnumOmitted, false)]
    [InlineData(DotNetEnumDiagnosticCodes.EnumNumbersNotPreserved, false)]
    [InlineData(DotNetEnumDiagnosticCodes.EnumNumbersNotPreserved, true)]
    void should_generate_without_errors(string diagnostic, bool optionalElementsOnly) =>
        _results[(diagnostic, optionalElementsOnly)].Generated.Diagnostics
            .Where(item => item.Severity == GenerationDiagnosticSeverity.Error).Select(item => item.Code).ShouldBeEmpty();

    [Theory]
    [InlineData(DotNetEnumDiagnosticCodes.FlagsEnumOmitted)]
    [InlineData(DotNetEnumDiagnosticCodes.EnumNumbersNotPreserved)]
    void should_report_one_omission_diagnostic_for_multiple_uses(string diagnostic) =>
        _results[(diagnostic, false)].Generated.Diagnostics.Count(item => item.Code == diagnostic).ShouldEqual(1);

    void Observe(string declaration, bool registered, bool optionalElementsOnly = false)
    {
        var members = optionalElementsOnly ? "List<Priority?> Elements" : "Priority Primary, List<Priority>? Secondary, Priority? Optional, List<Priority?> Elements";
        var project = EnumCommand(declaration, members);
        var input = registered ? AtomicCommand(project, RegisteredConcept(project, "Ordering.Priority")) : AtomicCommand(project);
        var contribution = DotNetEnumConceptFacts.AddToAtomic(new([project]), WithOptionalElementView(project, input));
        var diagnostic = registered ? DotNetEnumDiagnosticCodes.EnumNumbersNotPreserved : DotNetEnumDiagnosticCodes.FlagsEnumOmitted;
        _results[(diagnostic, optionalElementsOnly)] = (contribution, Generate(contribution));
    }
}
