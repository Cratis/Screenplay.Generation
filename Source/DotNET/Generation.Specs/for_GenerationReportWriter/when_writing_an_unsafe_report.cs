// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_GenerationReportWriter;

public class when_writing_an_unsafe_report : given.a_report
{
    Dictionary<string, ArgumentException?> _exceptions = null!;

    void Because()
    {
        var report = Create();
        var factWithSource = report.Facts[1];
        var range = factWithSource.Evidence.Source!;
        var cases = new Dictionary<string, GenerationReport>(StringComparer.Ordinal)
        {
            ["rooted-file"] = report with { Facts = report.Facts.SetItem(0, report.Facts[0] with { RealizationFiles = ["/abs/a.cs"] }) },
            ["non-nfc-subject"] = report with { Facts = report.Facts.SetItem(0, report.Facts[0] with { Subject = "Cafe\u0301" }) },
            ["unresolved-link"] = report with { Observations = [report.Observations[0] with { Facts = ["missing"] }] },
            ["unknown-enum"] = report with { Facts = report.Facts.SetItem(0, report.Facts[0] with { Purpose = (GenerationReportPurpose)999 }) },
            ["range-below-one"] = report with
            {
                Facts = report.Facts.SetItem(1, factWithSource with { Evidence = factWithSource.Evidence with { Source = range with { StartLine = 0 } } })
            },
            ["bad-fingerprint-hex"] = report with
            {
                Fingerprints = report.Fingerprints with { GeneratedSource = report.Fingerprints.GeneratedSource with { Value = new('g', 64) } }
            }
        };
        AddMeaningCases(cases);
        _exceptions = cases.ToDictionary(entry => entry.Key, entry => Catch.Exception<ArgumentException>(() => GenerationReportWriter.Write(entry.Value)), StringComparer.Ordinal);
    }

    [Theory]
    [InlineData("rooted-file", GenerationDiagnosticCodes.UnsafeReportValue)]
    [InlineData("non-nfc-subject", GenerationDiagnosticCodes.UnsafeReportValue)]
    [InlineData("unresolved-link", GenerationDiagnosticCodes.UnresolvedReportLink)]
    [InlineData("unknown-enum", GenerationDiagnosticCodes.UnclassifiedReportValue)]
    [InlineData("range-below-one", GenerationDiagnosticCodes.UnclassifiedReportValue)]
    [InlineData("bad-fingerprint-hex", GenerationDiagnosticCodes.UnclassifiedReportValue)]
    [InlineData("empty-segment", GenerationDiagnosticCodes.UnsafeReportValue)]
    [InlineData("invalid-identifier", GenerationDiagnosticCodes.UnsafeReportValue)]
    [InlineData("malformed-suffix", GenerationDiagnosticCodes.UnsafeReportValue)]
    [InlineData("dotted-concept", GenerationDiagnosticCodes.UnsafeReportValue)]
    [InlineData("colon-in-id", GenerationDiagnosticCodes.UnsafeReportValue)]
    [InlineData("non-nfc-name", GenerationDiagnosticCodes.UnsafeReportValue)]
    [InlineData("untrimmed-type", GenerationDiagnosticCodes.UnsafeReportValue)]
    [InlineData("untrimmed-slice-kind", GenerationDiagnosticCodes.UnsafeReportValue)]
    [InlineData("lone-surrogate", GenerationDiagnosticCodes.UnsafeReportValue)]
    [InlineData("duplicate-meaning", GenerationDiagnosticCodes.DuplicateReportIdentity)]
    [InlineData("duplicate-attribute-name", GenerationDiagnosticCodes.DuplicateReportIdentity)]
    [InlineData("duplicate-enum-name", GenerationDiagnosticCodes.DuplicateReportIdentity)]
    [InlineData("unknown-kind", GenerationDiagnosticCodes.UnclassifiedReportValue)]
    [InlineData("missing-slice-kind", GenerationDiagnosticCodes.UnclassifiedReportValue)]
    [InlineData("extra-slice-kind", GenerationDiagnosticCodes.UnclassifiedReportValue)]
    [InlineData("unknown-member", GenerationDiagnosticCodes.UnclassifiedReportValue)]
    [InlineData("unclassified-array", GenerationDiagnosticCodes.UnclassifiedReportValue)]
    [InlineData("missing-semantic", GenerationDiagnosticCodes.UnclassifiedReportValue)]
    [InlineData("dangling-meaning-link", GenerationDiagnosticCodes.UnresolvedReportLink)]
    [InlineData("meaning-link-on-report-only", GenerationDiagnosticCodes.UnclassifiedReportValue)]
    void should_refuse_with_the_expected_code(string fixture, string code) =>
        (_exceptions[fixture]?.Message.Contains(code, StringComparison.Ordinal) ?? false).ShouldBeTrue();

    static void AddMeaningCases(Dictionary<string, GenerationReport> cases)
    {
        var concept = Concept();
        var @event = new GenerationReportMeaning
        {
            Id = "event:Accounts.Opening.Open.Registered", Kind = "event", SliceKind = "stateChange",
            Definition = DefinitionOf(("properties", ItemsOf([])))
        };
        var attributes = DefinitionOf(("name", Text("pii")));
        cases["empty-segment"] = WithMeaning(@event with { Id = "event:Accounts..Open.Registered" });
        cases["invalid-identifier"] = WithMeaning(@event with { Id = "event:Accounts.Opening.Open.9Registered" });
        cases["malformed-suffix"] = WithMeaning(@event with { Id = "event:Accounts.Opening.Open.Registered~abc" });
        cases["dotted-concept"] = WithMeaning(concept with { Id = "concept:Accounts.Email" });
        cases["colon-in-id"] = WithMeaning(concept with { Id = "concept:Accounts:Email" });
        cases["non-nfc-name"] = WithMeaning(Concept(DefinitionOf(("name", Text("Cafe\u0301")))));
        cases["untrimmed-type"] = WithMeaning(concept with { Definition = SetMember(concept, "type", Text(" String")) });
        cases["untrimmed-slice-kind"] = WithMeaning(@event with { SliceKind = " stateChange" });
        cases["lone-surrogate"] = WithMeaning(Concept(DefinitionOf(("name", Text("pii")), ("reason", Text("\ud800")))));
        cases["duplicate-meaning"] = WithMeaning(concept, concept);
        cases["duplicate-attribute-name"] = WithMeaning(Concept(attributes, DefinitionOf(("name", Text("pii")), ("reason", Text("different")))));
        var enumName = DefinitionOf(("name", Text("open")));
        cases["duplicate-enum-name"] = WithMeaning(concept with
        {
            Definition = DefinitionOf(("type", Text("Enum")), ("values", ItemsOf(enumName, enumName)), ("attributes", ItemsOf([])), ("validations", ItemsOf([])))
        });
        cases["unknown-kind"] = WithMeaning(concept with { Kind = "unknown", Id = "unknown:Email" });
        cases["missing-slice-kind"] = WithMeaning(@event with { SliceKind = null });
        cases["extra-slice-kind"] = WithMeaning(concept with { SliceKind = "stateView" });
        cases["unknown-member"] = WithMeaning(concept with { Definition = SetMember(concept, "file", Text("Email.cs")) });
        cases["unclassified-array"] = WithMeaning(concept with { Definition = SetMember(concept, "type", ItemsOf([])) });
        cases["missing-semantic"] = Create() with { Meaning = [concept] };
        cases["dangling-meaning-link"] = WithLink(concept, "concept:Missing", GenerationReportDisposition.Represented);
        cases["meaning-link-on-report-only"] = WithLink(concept, concept.Id, GenerationReportDisposition.ReportOnly);
    }

    static GenerationReport WithLink(GenerationReportMeaning entry, string link, GenerationReportDisposition disposition)
    {
        var report = WithMeaning(entry);
        return report with { Facts = [report.Facts[0] with { Meaning = link, Disposition = disposition }, .. report.Facts.Skip(1)] };
    }

    static GenerationReportObjectValue SetMember(GenerationReportMeaning entry, string name, GenerationReportValue value) =>
        entry.Definition with { Members = entry.Definition.Members.SetItem(name, value) };
}
