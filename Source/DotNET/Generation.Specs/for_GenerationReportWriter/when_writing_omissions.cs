// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;

namespace Cratis.Screenplay.Generation.for_GenerationReportWriter;

public class when_writing_omissions : given.a_report
{
    static readonly GenerationReportOmission _policy = new() { Declaration = "policy:Managers", Kind = "policy" };
    static readonly GenerationReportOmission _authorization = new() { Declaration = "command:Sales.Orders.Place.PlaceOrder", Kind = "command", Part = "authorize" };

    string[] _written = [];
    Dictionary<string, ArgumentException?> _exceptions = null!;

    void Because()
    {
        var report = WithMeaning(Concept());
        using var document = JsonDocument.Parse(GenerationReportWriter.Write(report with { Omissions = [_policy, _authorization] }).AsMemory());
        _written = [.. document.RootElement.GetProperty("omissions").EnumerateArray().Select(omission => omission.GetRawText())];
        var cases = new Dictionary<string, GenerationReport>(StringComparer.Ordinal)
        {
            ["duplicate"] = report with { Omissions = [_policy, _policy] },
            ["without-meaning"] = Create() with { Omissions = [_policy] },
            ["non-nfc-declaration"] = report with { Omissions = [_policy with { Declaration = "policy:Cafe\u0301" }] },
            ["empty-kind"] = report with { Omissions = [_policy with { Kind = string.Empty }] },
            ["empty-part"] = report with { Omissions = [_policy with { Part = string.Empty }] }
        };
        _exceptions = cases.ToDictionary(entry => entry.Key, entry => Catch.Exception<ArgumentException>(() => GenerationReportWriter.Write(entry.Value)), StringComparer.Ordinal);
    }

    [Fact]
    void should_write_the_entries_ordered_by_id() => _written.ShouldEqual(
    [
        """{"declaration":"command:Sales.Orders.Place.PlaceOrder","id":"command:Sales.Orders.Place.PlaceOrder#authorize","kind":"command","part":"authorize"}""",
        """{"declaration":"policy:Managers","id":"policy:Managers","kind":"policy"}"""
    ]);

    [Theory]
    [InlineData("duplicate", GenerationDiagnosticCodes.DuplicateReportIdentity)]
    [InlineData("without-meaning", GenerationDiagnosticCodes.UnclassifiedReportValue)]
    [InlineData("non-nfc-declaration", GenerationDiagnosticCodes.UnsafeReportValue)]
    [InlineData("empty-kind", GenerationDiagnosticCodes.UnsafeReportValue)]
    [InlineData("empty-part", GenerationDiagnosticCodes.UnsafeReportValue)]
    void should_refuse_with_the_expected_code(string fixture, string code) =>
        (_exceptions[fixture]?.Message.Contains(code, StringComparison.Ordinal) ?? false).ShouldBeTrue();
}
