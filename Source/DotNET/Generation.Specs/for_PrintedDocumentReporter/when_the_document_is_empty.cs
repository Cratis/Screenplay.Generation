// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_PrintedDocumentReporter;

public class when_the_document_is_empty : given.a_printed_document
{
    PrintedDocumentReportResult _result = null!;

    void Because() => _result = Reporter.Report(Input with { Source = string.Empty, Links = [], ProvenanceOnly = [.. Input.Facts.Select(fact => fact.Id)] });

    [Fact]
    void should_fingerprint_the_empty_text() =>
        _result.Report!.Fingerprints.GeneratedSource!.Value.ShouldEqual("e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855");
}
