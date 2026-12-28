// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Screenplay.Diagnostics;
using Cratis.Screenplay.Syntax;

namespace Cratis.Screenplay.Generation.for_PrintedDocumentReporter;

public class when_the_syntax_cannot_be_checked : given.a_printed_document
{
    PrintedDocumentReportResult _result = null!;

    void Because()
    {
        // The JSON of the compiler refuses trees that are nested deeper than 96 levels.
        var application = Compiled(DocumentText);
        var deep = Enumerable.Range(0, 120).Aggregate(
            new FeatureSyntax("Deepest", [], [], SourceLocation.Start),
            (feature, level) => new($"Level{level}", [feature], [], SourceLocation.Start));
        var module = application.Modules.Single();
        var compiler = new given.a_fixed_compiler(application with { Modules = [module with { Features = [.. module.Features, deep] }] }, DocumentText);
        _result = new PrintedDocumentReporter(compiler, compiler).Report(Input);
    }

    [Fact] void should_still_report() => _result.Refusals.ShouldBeEmpty();
    [Fact] void should_say_that_it_did_not_check() => OmissionIds(_result).ShouldContain("application#uncheckedSyntax");
    [Fact] void should_keep_the_known_omissions() => OmissionIds(_result).ShouldContain("policy:Managers");
}
