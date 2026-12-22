// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator.when_lowering_composite_declarations;

public class and_a_type_has_no_properties : given.composite_declarations
{
    GeneratedScreenplayDefinition _result;
    SourceRange _source;

    void Because()
    {
        _source = new() { Path = "Incidents/Marker.cs", StartLine = 3, StartColumn = 1, EndLine = 3, EndColumn = 21 };
        var marker = Composite("Marker", Subject("Marker"));
        _result = Generate([
            marker with { Evidence = marker.Evidence with { Source = _source } },
            Composite("Contact", Subject("Contact"), Property("marker", "Marker", Subject("Marker"))),
            .. Event("IncidentLogged", "LogIncident", Property("contact", "Contact", Subject("Contact")), Property("marker", "Marker", Subject("Marker")))]);
    }

    [Fact] void should_succeed() => _result.IsSuccess.ShouldBeTrue();
    [Fact] void should_only_declare_the_type_with_properties() => _result.Application.Types.Select(_ => _.Name).ShouldEqual(["Contact"]);
    [Fact] void should_report_one_located_warning() => _result.Diagnostics
        .Where(_ => _.Code == GenerationDiagnosticCodes.IncompleteArtifact)
        .Select(_ => (_.Severity, _.Outcome, _.Subject, _.Source))
        .ShouldEqual([(GenerationDiagnosticSeverity.Warning, GenerationDiagnosticOutcome.Unsupported, Subject("Marker"), _source)]);
    [Fact] void should_account_for_the_omitted_type() => _result.AdapterRun.Facts
        .Single(_ => _.Fact is ArtifactFact fact && fact.Subject == Subject("Marker")).Disposition.ShouldEqual(GenerationFactDisposition.OmittedWithDiagnostic);
    [Fact] void should_keep_the_referencing_event() => _result.Source.ShouldContain("event IncidentLogged");
    [Fact] void should_keep_the_plain_type_name() => _result.Source.ShouldContain("marker Marker");
}
