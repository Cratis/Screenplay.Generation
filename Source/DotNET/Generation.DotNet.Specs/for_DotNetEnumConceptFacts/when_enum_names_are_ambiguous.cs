// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.for_DotNetEnumConceptFacts;

public class when_enum_names_are_ambiguous : given.an_enum_application
{
    const string First = "public enum Stage { Open, Closed }";
    const string Second = "public enum Stage { Packed, Sent }";
    static readonly string[] _otherTypes = [Second, "[System.Flags] public enum Stage { Packed = 1, Sent = 2 }", "public enum Stage { }", "public sealed record Stage(string Value);"];
    AdapterContribution[] _contributions;
    GeneratedScreenplayDefinition[] _generated;

    void Because()
    {
        _contributions = [.. _otherTypes.Select(other =>
        {
            var project = ProjectWith(true,
                new SourceFile("/workspace/Ordering/BillingStage.cs", $"namespace Billing;\n{First}"),
                new SourceFile("/workspace/Ordering/ShippingStage.cs", $"namespace Shipping;\n{other}"),
                new SourceFile("/workspace/Ordering/PlaceOrder.cs", "namespace Ordering; public sealed record PlaceOrder(Shipping.Stage Shipping, Billing.Stage Billing);"));
            return Nominate(project);
        })];
        _generated = [.. _contributions.Select(Generate)];
    }

    [Fact] void should_report_both_conflicts_in_subject_order() => Conflicts(0).Select(diagnostic => diagnostic.Subject.Value).ShouldEqual(
        ["dotnet://Ordering/Ordering/Billing.Stage", "dotnet://Ordering/Ordering/Shipping.Stage"]);

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    void should_locate_an_enum_that_could_capture_an_unbound_type(int index)
    {
        var conflict = Conflicts(index).Single();
        (conflict.Severity, conflict.Outcome, conflict.Source).ShouldEqual((
            GenerationDiagnosticSeverity.Warning, GenerationDiagnosticOutcome.Conflict, DeclarationRange(First, "BillingStage.cs")));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    void should_keep_the_consumers_without_either_concept(int index)
    {
        var result = _generated[index];
        result.IsSuccess.ShouldBeTrue();
        result.Source.ShouldContain("shipping Stage");
        result.Source.ShouldContain("billing Stage");
        result.Source.ShouldNotContain("concept Stage");
    }

    IEnumerable<GenerationDiagnostic> Conflicts(int index) => _contributions[index].Diagnostics.Where(diagnostic => diagnostic.Code == DotNetEnumDiagnosticCodes.EnumConceptNameConflict);
}
