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
        _exceptions = cases.ToDictionary(entry => entry.Key, entry => Catch.Exception<ArgumentException>(() => GenerationReportWriter.Write(entry.Value)), StringComparer.Ordinal);
    }

    [Theory]
    [InlineData("rooted-file", GenerationDiagnosticCodes.UnsafeReportValue)]
    [InlineData("non-nfc-subject", GenerationDiagnosticCodes.UnsafeReportValue)]
    [InlineData("unresolved-link", GenerationDiagnosticCodes.UnresolvedReportLink)]
    [InlineData("unknown-enum", GenerationDiagnosticCodes.UnclassifiedReportValue)]
    [InlineData("range-below-one", GenerationDiagnosticCodes.UnclassifiedReportValue)]
    [InlineData("bad-fingerprint-hex", GenerationDiagnosticCodes.UnclassifiedReportValue)]
    void should_refuse_with_the_expected_code(string fixture, string code) =>
        (_exceptions[fixture]?.Message.Contains(code, StringComparison.Ordinal) ?? false).ShouldBeTrue();
}
