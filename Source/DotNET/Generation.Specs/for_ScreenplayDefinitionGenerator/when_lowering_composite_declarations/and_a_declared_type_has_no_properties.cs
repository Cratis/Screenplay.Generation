// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator.when_lowering_composite_declarations;

public class and_a_declared_type_has_no_properties : given.composite_declarations
{
    GeneratedScreenplayDefinition _result;

    void Because()
    {
        var marker = Composite("Marker", Subject("Marker"));
        _result = Generate([
            new ArtifactDeclarationFact
            {
                Id = marker.Id,
                Subject = marker.Subject,
                Evidence = marker.Evidence,
                Definition = new() { Artifact = marker.Definition.Key, Name = marker.Definition.Name }
            },
            .. Event("IncidentLogged", "LogIncident", Property("marker", "Marker", Subject("Marker")))]);
    }

    [Fact] void should_succeed() => _result.IsSuccess.ShouldBeTrue();
    [Fact] void should_not_declare_the_type() => (_result.Application.Types ?? []).ShouldBeEmpty();
    [Fact] void should_report_one_warning() => _result.Diagnostics.Count(_ => _.Code == GenerationDiagnosticCodes.IncompleteArtifact).ShouldEqual(1);
    [Fact] void should_link_the_warning_to_the_declaration() => _result.AdapterRun.Facts
        .Single(_ => _.Fact is ArtifactDeclarationFact).Diagnostics.Select(_ => _.Code).ShouldEqual([GenerationDiagnosticCodes.IncompleteArtifact]);
}
