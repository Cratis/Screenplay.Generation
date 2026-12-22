// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;

namespace Cratis.Screenplay.Generation.for_GenerationReportWriter.given;

public class a_report : Specification
{
    protected static GenerationReport Create()
    {
        var arc = new GenerationReportIdentity { Id = "arc", Version = "1.0.0" };
        var fact = new GenerationReportFact
        {
            Id = "f2",
            Subject = "Shop:Other",
            Family = "relationship",
            Origin = GenerationReportFactOrigin.Direct,
            Purpose = GenerationReportPurpose.BusinessMeaning,
            Disposition = GenerationReportDisposition.NotRepresented,
            Producer = new() { Adapter = arc },
            Evidence = new() { Adapter = arc, Strength = EvidenceStrength.Conventional }
        };
        return new()
        {
            Adapters =
            [
                new()
                {
                    Id = arc.Id,
                    Version = arc.Version,
                    SourceLanguage = AdapterSourceLanguage.CSharp,
                    Category = AdapterCategory.ApplicationFramework,
                    Considered = true,
                    Probed = true,
                    Executed = true,
                    Outcome = AdapterRunDisposition.Admitted,
                    Disposition = GenerationReportDisposition.ReportOnly
                }
            ],
            Facts = [fact, RepresentedFact(fact, arc)],
            Fingerprints = new()
            {
                GeneratedSource = new() { Algorithm = "play-utf8-sha256", Version = 1, Value = new('a', 64) },
                Realization = new() { Algorithm = "realization-jcs-sha256", Version = 2, Value = new('b', 64) }
            },
            Observations =
            [
                new()
                {
                    Id = new('c', 64),
                    Code = "GEN0039",
                    Severity = GenerationDiagnosticSeverity.Warning,
                    Outcome = GenerationDiagnosticOutcome.Unsupported,
                    Purpose = GenerationReportPurpose.BusinessMeaning,
                    Category = GenerationReportCategory.Uncertainty,
                    Disposition = GenerationReportDisposition.NotRepresented,
                    Producer = new() { Stage = GenerationReportStage.Lowering },
                    Facts = ["f2", "f1", "f2"],
                    Subject = "Shop:Other"
                }
            ],
            Projects = [new() { Id = "Shop" }]
        };
    }

    protected static GenerationReport WithMeaning(params GenerationReportMeaning[] meaning)
    {
        var report = Create();
        return report with
        {
            Meaning = [.. meaning],
            Fingerprints = report.Fingerprints with { Semantic = new() { Algorithm = "meaning-jcs-sha256", Version = 1, Value = new('d', 64) } }
        };
    }

    protected static GenerationReportMeaning Concept(params GenerationReportObjectValue[] attributes) => new()
    {
        Id = "concept:Email",
        Kind = "concept",
        Definition = DefinitionOf(("type", Text("String")), ("attributes", ItemsOf(attributes)), ("validations", ItemsOf([])))
    };

    protected static GenerationReportObjectValue DefinitionOf(params (string Name, GenerationReportValue Value)[] members) =>
        new() { Members = members.ToImmutableSortedDictionary(member => member.Name, member => member.Value, StringComparer.Ordinal) };

    protected static GenerationReportArrayValue ItemsOf(params GenerationReportValue[] items) => new() { Items = [.. items] };

    protected static GenerationReportTextValue Text(string value) => new() { Value = value };

    static GenerationReportFact RepresentedFact(GenerationReportFact fact, GenerationReportIdentity arc) => fact with
    {
        Id = "f1",
        Subject = "Shop:Café \"Q\"",
        Family = "artifact",
        Disposition = GenerationReportDisposition.Represented,
        Evidence = new()
        {
            Adapter = arc,
            Strength = EvidenceStrength.Exact,
            Source = new()
            {
                Document = GenerationReportDocument.Authored,
                File = new() { Project = "Shop", Path = "B.cs" },
                StartLine = 1,
                StartColumn = 1,
                EndLine = 2,
                EndColumn = 3
            }
        },
        RealizationFiles = ["b.cs", "a.cs", "b.cs"]
    };
}
