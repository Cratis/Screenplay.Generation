// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator.when_an_inferred_composite_meets_a_concept;

public class and_a_nested_artifact_references_itself : given.a_composite_and_a_concept
{
    GeneratedScreenplayDefinition _result = null!;

    void Because()
    {
        var value = Composite();
        var subject = new SubjectId { Value = "dotnet://Banking/Events.Node" };
        var node = Composite("Node", subject);
        var (valueDeclaration, valueUse) = Field(value, "node", "Node", subject);
        var (nodeDeclaration, nodeUse) = Field(node, "next", "Node", subject);
        var recorded = Event("Node", "Recording");
        var (nextDeclaration, nextUse) = Field(recorded.OfType<ArtifactFact>().Single(), "next", "Node", subject);
        var policy = new TypeUseBindingPolicyFact
        {
            Id = new() { Value = "critter-stack:next-policy" }, Subject = subject, Evidence = nextUse.Evidence,
            Definition = new() { TypeUse = nextUse.Id, Policy = TypeUseBindingPolicyKind.ConceptOnlyWithUnboundFallback }
        };
        GenerationFact[] application =
        [
            .. Owner(), .. recorded, nextDeclaration, nextUse, policy,
            value, valueDeclaration, valueUse, node, nodeDeclaration, nodeUse
        ];
        _result = Generate(application, ConceptFacts());
    }

    [Fact] void should_withdraw_the_composite_role() => CompositeNames(_result).ShouldBeEmpty();
    [Fact] void should_keep_the_artifact() => _result.Source.ShouldContain("event Node");
    [Fact] void should_not_report_a_cycle() => _result.Diagnostics.Select(_ => _.Code).ShouldNotContain(GenerationDiagnosticCodes.CyclicCompositeType);
}
