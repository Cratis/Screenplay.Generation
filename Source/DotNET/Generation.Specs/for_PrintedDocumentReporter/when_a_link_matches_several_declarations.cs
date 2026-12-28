// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Screenplay.Syntax;

namespace Cratis.Screenplay.Generation.for_PrintedDocumentReporter;

public class when_a_link_matches_several_declarations : given.a_printed_document
{
    PrintedDocumentReportResult _identical = null!;
    PrintedDocumentReportResult _omitted = null!;
    PrintedDocumentReportResult _normalized = null!;
    PrintedDocumentReportResult _unrelated = null!;

    void Because()
    {
        var application = Compiled(DocumentText);
        var concept = application.Concepts.Single();
        var policy = application.Policies.Single();
        _identical = Report(application with { Concepts = [concept, concept with { }] }, EventLink with { Kind = "concept", Path = [], Name = concept.Name });
        _omitted = Report(application with { Policies = [policy, policy with { }] }, EventLink with { Kind = "policy", Path = [], Name = policy.Name });
        _normalized = Report(
            application with { Policies = [policy with { Name = "Caf\u00E9" }, policy with { Name = "Cafe\u0301" }] },
            EventLink with { Kind = "policy", Path = [], Name = "Caf\u00E9" });
        _unrelated = Report(application with { Policies = [policy, policy with { }] }, EventLink);
    }

    [Fact] void should_refuse_declarations_that_share_a_meaning_entry() => Codes(_identical).ShouldEqual([GenerationDiagnosticCodes.DuplicateReportIdentity]);
    [Fact] void should_refuse_declarations_that_share_an_omission() => Codes(_omitted).ShouldEqual([GenerationDiagnosticCodes.DuplicateReportIdentity]);
    [Fact] void should_refuse_names_that_normalize_to_one_omission() => Codes(_normalized).ShouldEqual([GenerationDiagnosticCodes.DuplicateReportIdentity]);
    [Fact] void should_not_refuse_links_to_other_declarations() => _unrelated.Refusals.ShouldBeEmpty();

    PrintedDocumentReportResult Report(ApplicationSyntax application, PrintedDeclarationLink link)
    {
        var compiler = new given.a_fixed_compiler(application, DocumentText);
        return new PrintedDocumentReporter(compiler, compiler).Report(Input with { Links = [link] });
    }
}
