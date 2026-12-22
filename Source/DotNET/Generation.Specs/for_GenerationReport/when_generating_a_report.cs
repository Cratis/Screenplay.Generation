// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Cryptography;
using System.Text.Json;

namespace Cratis.Screenplay.Generation.for_GenerationReport;

public class when_generating_a_report : given.a_report_fixture
{
    GenerationReportResult _result = null!;
    GeneratedScreenplayDefinition _ordinary = null!;
    (string? Name, string? Version) _schema;

    void Because()
    {
        var snapshot = Realized();
        _result = Report(snapshot);
        _ordinary = Generator.Generate(snapshot, Options);
        if (_result.Report is not null)
        {
            using var document = JsonDocument.Parse(Json(_result));
            var root = document.RootElement;
            _schema = (root.GetProperty("schema").GetString(), root.GetProperty("schemaVersion").GetString());
        }
    }

    [Fact] void should_return_the_same_definition_as_generate() => DefinitionOf(_result.Definition).ShouldEqual(DefinitionOf(_ordinary));
    [Fact] void should_return_no_refusals() => _result.Refusals.ShouldBeEmpty();

    [Fact] void should_write_the_schema_and_version() => _schema.ShouldEqual(("cratis.screenplay.generation.report", "0.3"));

    [Fact] void should_mark_the_event_artifact_represented() => FactOf("event:AccountOpened").Disposition.ShouldEqual(GenerationReportDisposition.Represented);
    [Fact] void should_mark_the_legacy_document_not_represented() => FactOf("legacy-1").Disposition.ShouldEqual(GenerationReportDisposition.NotRepresented);

    [Fact]
    void should_map_every_fact_disposition()
    {
        var run = _result.Definition.AdapterRun!;
        var facts = run.Facts.Concat(run.Derivation!.Facts);
        facts.Select(record => FactOf(record.Fact.Id.Value).Disposition == ExpectedDisposition(record.Disposition)).All(matches => matches).ShouldBeTrue();
    }

    [Fact]
    void should_link_the_omission_to_the_legacy_document()
    {
        var omission = ObservationOf(_result, GenerationDiagnosticCodes.UnsupportedArtifact);
        (omission.Facts.Contains("legacy-1"), omission.Disposition).ShouldEqual((true, GenerationReportDisposition.NotRepresented));
    }

    [Fact]
    void should_locate_the_omission_by_file_identity()
    {
        var source = ObservationOf(_result, GenerationDiagnosticCodes.UnsupportedArtifact).Source!;
        (source.File, source.Document, source.StartLine).ShouldEqual((
            new GenerationReportFile { Project = "Students/Students", Path = "Student.cs" }, GenerationReportDocument.Authored, 5));
    }

    [Fact] void should_list_the_realization_file() => FactOf("legacy-1").RealizationFiles.ShouldContainOnly("Student.cs");
    [Fact] void should_list_the_referenced_project() => _result.Report!.Projects.Select(project => project.Id).ShouldContainOnly("Students/Students");
    [Fact] void should_attribute_the_note_to_the_contribution_even_when_execution_copies_it() => ObservationOf(_result, ContributionNote.Code).Producer.ShouldEqual(Producer(GenerationReportStage.Contribution));

    [Fact]
    void should_classify_the_contribution_note_by_its_linked_fact()
    {
        var note = ObservationOf(_result, ContributionNote.Code);
        (note.Facts.Contains("event:AccountOpened"), note.Purpose, note.Category)
            .ShouldEqual((true, GenerationReportPurpose.BusinessMeaning, GenerationReportCategory.Uncertainty));
    }

    [Fact] void should_fingerprint_the_report_bytes() => _result.ReportBytes!.Value.ShouldEqual(Convert.ToHexStringLower(SHA256.HashData(_result.CanonicalBytes.AsSpan())));

    [Fact]
    void should_return_producer_versions() => new[] { _result.Producer.Generation, _result.Producer.Screenplay }
        .All(version => version.Length > 0 && !version.Contains('+')).ShouldBeTrue();

    GenerationReportFact FactOf(string id) => _result.Report!.Facts.Single(fact => fact.Id == id);

    GenerationReportProducerReference Producer(GenerationReportStage stage) => new() { Adapter = new() { Id = Adapter.Id, Version = Adapter.Version }, Stage = stage };

    static GenerationReportObservation ObservationOf(GenerationReportResult result, string code) => result.Report!.Observations.Single(observation => observation.Code == code);

    static (string Source, string Diagnostics, string Run) DefinitionOf(GeneratedScreenplayDefinition definition) =>
        (definition.Source, AdapterRunProjection(definition.Diagnostics), AdapterRunProjection(definition.AdapterRun));

    static GenerationReportDisposition ExpectedDisposition(GenerationFactDisposition disposition) => disposition switch
    {
        GenerationFactDisposition.Lowered or GenerationFactDisposition.PartiallyLowered => GenerationReportDisposition.Represented,
        GenerationFactDisposition.ProvenanceOnly => GenerationReportDisposition.ReportOnly,
        GenerationFactDisposition.OmittedWithDiagnostic => GenerationReportDisposition.NotRepresented,
        GenerationFactDisposition.Conflicted => GenerationReportDisposition.Unresolved,
        _ => throw new ArgumentOutOfRangeException(nameof(disposition))
    };
}
