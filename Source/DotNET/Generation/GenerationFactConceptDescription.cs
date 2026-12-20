// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation;

/// <summary>
/// Names the subject and family of an admitted concept or specification fact for the diagnostics raised about it.
/// </summary>
internal static class GenerationFactConceptDescription
{
    public static SubjectId ConceptSubject(GenerationFact fact) => fact switch
    {
        ConceptRepresentationFact representation => representation.Definition.Concept,
        ConceptAttributeFact attribute => attribute.Definition.Concept,
        ConceptValidationRuleFact validation => validation.Definition.Concept,
        _ => SpecificationSubject(fact)
    };

    public static string DomainFamily(GenerationFact fact) => fact switch
    {
        ConceptRepresentationFact => "concept representation",
        ConceptAttributeFact => "concept attribute",
        ConceptValidationRuleFact => "concept validation rule",
        _ => SpecificationFamily(fact)
    };

    static SubjectId SpecificationSubject(GenerationFact fact) => fact switch
    {
        SpecificationScenarioFact scenario => scenario.Definition.Key.Scenario,
        SpecificationStepFact step => step.Definition.Key.Scenario.Scenario,
        SpecificationValueFact value => value.Definition.Key.Step.Scenario.Scenario,
        _ => fact.Subject
    };

    static string SpecificationFamily(GenerationFact fact) => fact switch
    {
        SpecificationScenarioFact => "specification scenario",
        SpecificationStepFact => "specification step",
        SpecificationValueFact => "specification value",
        _ => "generation"
    };
}
