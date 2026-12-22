// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.for_DotNetEnumConceptFacts;

public class when_a_jagged_view_shares_a_name_with_a_used_enum : given.an_enum_application
{
    AdapterContribution _contribution;

    void Because()
    {
        var project = ProjectWith(
            true,
            new SourceFile("/workspace/Ordering/Used.cs", "namespace Billing;\npublic enum Color { Red, Green }"),
            new SourceFile("/workspace/Ordering/Hidden.cs", "namespace Shipping;\npublic enum Color { Blue, Black }"),
            new SourceFile("/workspace/Ordering/PlaceOrder.cs", "namespace Ordering; public sealed record PlaceOrder(Billing.Color Used, Shipping.Color[][] Jagged);"));
        var context = new DotNetAnalysisContext([project]);
        var command = Command(project);
        var type = TypeNamed(project.Compilation, "Ordering.PlaceOrder");
        var jagged = type.GetMembers("Jagged").OfType<IPropertySymbol>().Single().Type;
        GenerationFact OptedIn(GenerationFact fact) =>
            fact is ArtifactMemberTypeUseFact use && string.Equals(use.Definition.Member.Name, "jagged", StringComparison.Ordinal) &&
            DotNetTypeUseCompatibility.TryCreateLegacyJaggedArrayMember(jagged, context, use.Definition.Member, out var definition)
                ? use with { Definition = definition }
                : fact;
        _contribution = Nominate(project, [command, .. DotNetTypeUseFacts.Emit(type, command.Definition.Key, context, command.Evidence).Select(OptedIn)]);
    }

    [Fact] void should_keep_the_enum_the_ordinary_member_uses() => _contribution.Facts.OfType<ConceptRepresentationFact>()
        .Select(fact => fact.Definition.Concept.Value).ShouldEqual("dotnet://Ordering/Ordering/Billing.Color");
    [Fact] void should_not_report_a_captured_name() => _contribution.Diagnostics.ShouldBeEmpty();
}
