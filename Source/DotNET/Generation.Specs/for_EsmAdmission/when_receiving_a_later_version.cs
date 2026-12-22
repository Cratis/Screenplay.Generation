// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using Cratis.Screenplay.CanonicalCorpus;

namespace Cratis.Screenplay.Generation.for_EsmAdmission;

public class when_receiving_a_later_version : Specification
{
    (string Corpus, int Version, ImmutableArray<byte> Bytes)[] _inputs = [];
    Refusal[] _refusals = [];

    void Establish() => _inputs =
    [
        (nameof(EventRoutesCorpus), 8, EventRoutesCorpus.V8.EsmBytes),
        (nameof(PublicEventsCorpus), 9, PublicEventsCorpus.V9.EsmBytes),
        (nameof(ReactionIdentityCorpus), 10, ReactionIdentityCorpus.V10.EsmBytes),
        .. EsmGoldenVectors.Versions.Where(version => version > 7).Union([8, 9, 10])
            .Select(version => (nameof(EsmGoldenVectors), version, EsmGoldenVectors.Get(version).Bytes))
    ];

    void Because() => _refusals = [.. _inputs.SelectMany(input => new[] { EsmSurface.Reading, EsmSurface.ReverseRecovery }
        .Select(surface =>
        {
            var bytes = input.Bytes.ToArray();
            var read = EsmCanonicalReader.Read(bytes, surface);
            var policy = EsmAdmission.Evaluate(new((uint)input.Version, 0), new((uint)input.Version, 0), surface);
            return new Refusal($"{input.Corpus} v{input.Version} on {surface}", input.Version, read, policy, input.Bytes.AsSpan().SequenceEqual(bytes));
        }))];

    [Fact] void should_refuse_the_version_not_the_input() => CasesFailing(result =>
        result.Read.Decision.Disposition == EsmDisposition.Refused && result.Read.Decision.Reason == EsmAdmissionReason.UnsupportedVersion).ShouldBeEmpty();
    [Fact] void should_not_release_a_model_or_report_success() => CasesFailing(result =>
        result.Read.Model is null && !result.Read.IsAdmitted && !result.Read.IsSuccess).ShouldBeEmpty();
    [Fact] void should_report_exactly_one_diagnostic() => CasesFailing(result => result.Read.Diagnostics.Length == 1).ShouldBeEmpty();
    [Fact] void should_use_the_stable_refusal_code() => CasesFailing(result => result.Read.Diagnostics.Single().Code == "GEN0065").ShouldBeEmpty();
    [Fact] void should_report_an_error() => CasesFailing(result => result.Read.Diagnostics.Single().Severity == GenerationDiagnosticSeverity.Error).ShouldBeEmpty();
    [Fact] void should_report_unsupported_semantics() => CasesFailing(result => result.Read.Diagnostics.Single().Outcome == GenerationDiagnosticOutcome.Unsupported).ShouldBeEmpty();
    [Fact] void should_identify_both_versions() => CasesFailing(result => result.Read.Diagnostics.Single().Message
        .Contains($"language {result.Version}.0 / semantic {result.Version}.0", StringComparison.Ordinal)).ShouldBeEmpty();
    [Fact] void should_link_the_admission_issue_for_the_version() => CasesFailing(result => result.Read.Diagnostics.Single().Message
        .Contains($"https://github.com/Cratis/Screenplay.Generation/issues/{ExpectedIssue(result.Version)}.", StringComparison.Ordinal)).ShouldBeEmpty();
    [Fact] void should_agree_with_direct_admission_evaluation() => CasesFailing(result =>
        result.Read.Decision.Surface == result.Policy.Surface &&
        result.Read.Decision.Disposition == result.Policy.Disposition &&
        result.Read.Decision.Reason == result.Policy.Reason &&
        result.Read.Diagnostics.SequenceEqual(result.Policy.Diagnostics)).ShouldBeEmpty();
    [Fact] void should_preserve_the_original_bytes() => CasesFailing(result => result.BytesPreserved).ShouldBeEmpty();

    static int ExpectedIssue(int version) => version switch
    {
        8 => 72,
        9 => 74,
        10 => 75,
        _ => 71
    };

    IEnumerable<string> CasesFailing(Func<Refusal, bool> satisfies) => _refusals.Where(result => !satisfies(result)).Select(result => result.Case);

    sealed record Refusal(string Case, int Version, EsmCanonicalReadResult Read, EsmAdmissionDecision Policy, bool BytesPreserved);
}
