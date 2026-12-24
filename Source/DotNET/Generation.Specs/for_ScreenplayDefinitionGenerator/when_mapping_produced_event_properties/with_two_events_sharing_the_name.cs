// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator.when_mapping_produced_event_properties;

public class with_two_events_sharing_the_name : given.a_production_to_map
{
    const string Other = "ProjectRegisteredElsewhere";

    GeneratedScreenplayDefinition _result;
    GeneratedScreenplayDefinition _reversed;
    GeneratedScreenplayDefinition _without;

    void Because()
    {
        GenerationFact[] facts =
        [
            .. Registration([Property("name"), Property("title")], [Property("name")]),
            .. Artifact(ArtifactKind.Event, Other, "Elsewhere", GenerationSliceKind.StateChange, 4, properties: [Property("name"), Property("title")])
                .Select(Named),
            Relation(RelationshipKind.Produces, Command, Other)
        ];
        var mapping = Mappings(Map("name", "title"));
        mapping = mapping with { Definition = mapping.Definition with { Production = mapping.Definition.Production with { Target = SubjectOf(Other) } } };
        _without = Generate(facts);
        _result = Generate([.. facts, mapping]);
        _reversed = Generate([.. facts.Append(mapping).Reverse()]);
    }

    [Fact] void should_keep_the_document_unchanged() => _result.Source.ShouldEqual(_without.Source);
    [Fact] void should_report_the_ambiguous_name() => _result.Diagnostics.Where(_ => _.Code == "GEN0110").Select(_ => _.Message).ShouldContainOnly(
        "Command 'RegisterProject' produces 'ProjectRegistered' with unusable mappings: more than one event is named 'ProjectRegistered'");
    [Fact] void should_omit_the_mapping_fact() => MappingRecord(_result).Disposition.ShouldEqual(GenerationFactDisposition.OmittedWithDiagnostic);
    [Fact] void should_write_the_same_document_in_either_order() => _reversed.Source.ShouldEqual(_result.Source);
    [Fact] void should_report_the_same_in_either_order() => Describe(_reversed.Diagnostics).ShouldEqual(Describe(_result.Diagnostics));
    [Fact] void should_not_report_without_a_mapping_fact() => _without.Diagnostics.Select(_ => _.Code).Intersect(["GEN0109", "GEN0110"]).ShouldBeEmpty();

    static GenerationFact Named(GenerationFact fact) => fact is ArtifactFact artifact
        ? artifact with { Definition = artifact.Definition with { Name = Event } }
        : fact;
}
