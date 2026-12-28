// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;

namespace Cratis.Screenplay.Generation;

sealed class GenerationReportValidator(GenerationReport report, GenerationReportFormat format)
{
    readonly ImmutableArray<GenerationDiagnostic>.Builder _refusals = ImmutableArray.CreateBuilder<GenerationDiagnostic>();
    readonly ILookup<string, GenerationReportFact> _facts = report.Facts.ToLookup(fact => fact.Id, StringComparer.Ordinal);
    readonly HashSet<string> _meaning = report.Meaning.Select(entry => entry.Id).ToHashSet(StringComparer.Ordinal);
    readonly HashSet<string> _omittedDeclarations = report.Omissions.Where(omission => omission.Part is null)
        .Select(omission => omission.Id).ToHashSet(StringComparer.Ordinal);

    public static ImmutableArray<GenerationDiagnostic> Validate(GenerationReport report, GenerationReportFormat format) =>
        new GenerationReportValidator(report, format).Validate();

    public static GenerationDiagnostic Refusal(string code, string member, string? fact = null) => new()
    {
        Code = code,
        Severity = GenerationDiagnosticSeverity.Error,
        Outcome = GenerationDiagnosticOutcome.Unsupported,
        Message = $"Invalid generation report member: {member}.",
        Facts = fact is not null && IsSafeIdentity(fact) ? [new FactId { Value = fact }] : []
    };

    public static bool HasCoordinates(int startLine, int startColumn, int endLine, int endColumn) =>
        startLine >= 1 && startColumn >= 1 && endLine >= 1 && endColumn >= 1;

    static bool IsSafeIdentity(string value) =>
        AdapterContributionText.IsNormalized(value, allowWhitespace: true) &&
        value[0] is not ('/' or '\\' or '~') &&
        !(value.Length > 1 && char.IsAsciiLetter(value[0]) && value[1] == ':');

    static bool IsObservationProducer(GenerationReportProducerReference producer) => producer switch
    {
        { Adapter: not null, Rule: null, Stage: GenerationReportStage.Probe or GenerationReportStage.Execution or GenerationReportStage.Contribution or GenerationReportStage.Admission } => true,
        { Adapter: null, Rule: not null, Stage: null } => true,
        { Adapter: null, Rule: null, Stage: GenerationReportStage.Host or GenerationReportStage.Resolution or GenerationReportStage.Lowering or GenerationReportStage.Verification or GenerationReportStage.Disposition } => true,
        _ => false
    };

    static bool ConflictingRules(IEnumerable<GenerationReportRule> rules)
    {
        var canonical = rules.Select(GenerationReportDocumentMapping.Canonicalize).ToArray();
        var first = canonical[0];
        return canonical.Skip(1).Any(rule => !rule.Inputs.AsSpan().SequenceEqual(first.Inputs.AsSpan()) || !rule.Outputs.AsSpan().SequenceEqual(first.Outputs.AsSpan()));
    }

    ImmutableArray<GenerationDiagnostic> Validate()
    {
        ValidateIdentities();

        foreach (var project in report.Projects)
        {
            Identity(project.Id, "projects.id");
        }

        foreach (var adapter in report.Adapters)
        {
            Adapter(adapter);
        }

        foreach (var rule in report.Rules)
        {
            Rule(rule);
        }

        foreach (var fact in report.Facts)
        {
            Fact(fact);
        }

        foreach (var observation in report.Observations)
        {
            Observation(observation);
        }

        Fingerprint(report.Fingerprints.GeneratedSource, "fingerprints.generatedSource");
        Fingerprint(report.Fingerprints.Realization, "fingerprints.realization");
        Classified(report.Fingerprints.Realization.Version == GenerationReportProjector.RealizationVersion, "fingerprints.realization.version");
        if (report.Fingerprints.Semantic is { } semantic)
        {
            Fingerprint(semantic, "fingerprints.semantic");
            Classified(semantic.Algorithm == GenerationReportProjector.SemanticAlgorithm, "fingerprints.semantic.algorithm");
            Classified(semantic.Version == 1, "fingerprints.semantic.version");
        }

        GenerationReportMeaningSchema.Validate(report, (code, path) => Refuse(code, path));
        Omissions();
        return AdapterRunCanonicalizer.Diagnostics(_refusals);
    }

    void ValidateIdentities()
    {
        foreach (var duplicate in _facts.Where(group => group.Count() > 1))
        {
            Refuse(GenerationDiagnosticCodes.DuplicateReportIdentity, new("facts.id", duplicate.Key));
        }

        if (report.Rules.GroupBy(rule => (rule.Id, rule.Version)).Any(group => group.Skip(1).Any() && ConflictingRules(group)))
        {
            Refuse(GenerationDiagnosticCodes.DuplicateReportIdentity, "rules");
        }
    }

    void Omissions()
    {
        Classified(report.Fingerprints.Semantic is not null || report.Omissions.IsEmpty, "fingerprints.semantic");
        if (report.Omissions.GroupBy(omission => omission.Id, StringComparer.Ordinal).Any(group => group.Skip(1).Any()))
        {
            Refuse(GenerationDiagnosticCodes.DuplicateReportIdentity, "omissions.id");
        }

        foreach (var omission in report.Omissions)
        {
            Identity(omission.Declaration, "omissions.declaration");
            Text(omission.Kind, "omissions.kind");
            if (omission.Part is not null)
            {
                Text(omission.Part, "omissions.part");
            }
        }
    }

    void Adapter(GenerationReportAdapter adapter)
    {
        Identity(adapter.Id, "adapters.id");
        Identity(adapter.Version, "adapters.version");
        Classified(Enum.IsDefined(adapter.SourceLanguage), "adapters.sourceLanguage");
        Classified(Enum.IsDefined(adapter.Category), "adapters.category");
        Known(adapter.Outcome, "adapters.outcome");
        Known(adapter.Disposition, "adapters.disposition");
        foreach (var probe in adapter.ProbeEvidence)
        {
            if (probe.ApiCapability is not null)
            {
                Text(probe.ApiCapability, "adapters.probeEvidence.apiCapability");
            }

            if (probe.Subject is not null)
            {
                Identity(probe.Subject, "adapters.probeEvidence.subject");
            }

            Source(probe.Source, "adapters.probeEvidence.source");
        }
    }

    void Rule(GenerationReportRule rule)
    {
        Identity(rule.Id, "rules.id");
        Identity(rule.Version, "rules.version");
        Links(rule.Inputs, "rules.inputs");
        Links(rule.Outputs, "rules.outputs");
    }

    void Fact(GenerationReportFact fact)
    {
        var target = new ReportMember("facts", fact.Id);
        Identity(fact.Id, target.Child("id"));
        Identity(fact.Subject, target.Child("subject"));
        Text(fact.Family, target.Child("family"));
        Known(fact.Origin, target.Child("origin"));
        Known(fact.Purpose, target.Child("purpose"));
        Known(fact.Disposition, target.Child("disposition"));
        ProducerIdentities(fact.Producer, target.Child("producer"));
        var classifiedProducer = fact.Origin switch
        {
            GenerationReportFactOrigin.Direct => fact.Producer is { Adapter: not null, Rule: null, Stage: null },
            GenerationReportFactOrigin.Derived => fact.Producer is { Adapter: null, Rule: not null, Stage: null },
            _ => false
        };
        Classified(classifiedProducer, target.Child("producer"));
        Evidence(fact.Evidence, target.Child("evidence"));
        Links(fact.Inputs, target.Child("inputs"));
        foreach (var evidence in fact.LineageEvidence)
        {
            Evidence(evidence, target.Child("lineageEvidence"));
        }

        foreach (var file in fact.RealizationFiles)
        {
            PortablePath(file, target.Child("realizationFiles"));
        }

        if (fact.Meaning is { } meaning)
        {
            if (!_meaning.Contains(meaning))
            {
                Refuse(GenerationDiagnosticCodes.UnresolvedReportLink, target.Child("meaning"));
            }

            Classified(fact.Disposition == GenerationReportDisposition.Represented, target.Child("meaning"));
        }

        if (fact.Omission is { } omission)
        {
            if (!_omittedDeclarations.Contains(omission))
            {
                Refuse(GenerationDiagnosticCodes.UnresolvedReportLink, target.Child("omission"));
            }

            Classified(
                format.LinkBasis is not null && fact is { Meaning: null, Disposition: GenerationReportDisposition.Represented },
                target.Child("omission"));
        }
    }

    void Observation(GenerationReportObservation observation)
    {
        Text(observation.Id, "observations.id");
        Text(observation.Code, "observations.code");
        Classified(Enum.IsDefined(observation.Severity), "observations.severity");
        if (observation.Outcome is { } outcome)
        {
            Classified(Enum.IsDefined(outcome), "observations.outcome");
        }

        Known(observation.Purpose, "observations.purpose");
        Known(observation.Category, "observations.category");
        Known(observation.Disposition, "observations.disposition");
        ProducerIdentities(observation.Producer, "observations.producer");
        Classified(IsObservationProducer(observation.Producer), "observations.producer");
        Links(observation.Facts, "observations.facts");
        if (observation.Lineage is { } lineage)
        {
            Identity(lineage.Rule, "observations.lineage.rule");
            Links(lineage.Inputs, "observations.lineage.inputs");
            foreach (var evidence in lineage.Evidence)
            {
                Evidence(evidence, "observations.lineage.evidence");
            }
        }

        if (observation.Subject is not null)
        {
            Identity(observation.Subject, "observations.subject");
        }

        Source(observation.Source, "observations.source");
    }

    void ProducerIdentities(GenerationReportProducerReference producer, ReportMember member)
    {
        if (producer.Adapter is { } adapter)
        {
            Identity(adapter, member.Child("adapter"));
        }

        if (producer.Rule is { } rule)
        {
            Identity(rule, member.Child("rule"));
        }
    }

    void Evidence(GenerationReportEvidence evidence, ReportMember member)
    {
        Identity(evidence.Adapter, member.Child("adapter"));
        Classified(Enum.IsDefined(evidence.Strength), member.Child("strength"));
        Source(evidence.Source, member.Child("source"));
    }

    void Source(GenerationReportSourceRange? source, ReportMember member)
    {
        if (source is null)
        {
            return;
        }

        Known(source.Document, member.Child("document"));
        Classified(HasCoordinates(source.StartLine, source.StartColumn, source.EndLine, source.EndColumn), member);
        if (source.File is { } file)
        {
            var fileMember = member.Child("file");
            Classified(source.Document == GenerationReportDocument.Authored, fileMember);
            Identity(file.Project, fileMember.Child("project"));
            PortablePath(file.Path, fileMember.Child("path"));
        }
    }

    void Fingerprint(GenerationReportFingerprint fingerprint, ReportMember member)
    {
        Text(fingerprint.Algorithm, member.Child("algorithm"));
        Text(fingerprint.Value, member.Child("value"));
        Classified(fingerprint.Value is { Length: 64 } && fingerprint.Value.All(character => character is (>= '0' and <= '9') or (>= 'a' and <= 'f')), member.Child("value"));
    }

    void Links(ImmutableArray<string> links, ReportMember member)
    {
        foreach (var link in links)
        {
            Identity(link, member);
            if (_facts[link].Count() != 1)
            {
                Refuse(GenerationDiagnosticCodes.UnresolvedReportLink, member);
            }
        }
    }

    void PortablePath(string value, ReportMember member) => Safe(SourcePathRules.IsPortableRelativePath(value), member);

    void Text(string value, ReportMember member) => Safe(AdapterContributionText.IsNormalized(value, allowWhitespace: true), member);

    void Identity(string value, ReportMember member) => Safe(IsSafeIdentity(value), member);

    void Identity(GenerationReportIdentity identity, ReportMember member)
    {
        Identity(identity.Id, member.Child("id"));
        Identity(identity.Version, member.Child("version"));
    }

    void Known<T>(T value, ReportMember member)
        where T : struct, Enum =>
        Classified(Enum.GetName(value) is not (null or "Unknown"), member);

    void Classified(bool classified, ReportMember member)
    {
        if (!classified)
        {
            Refuse(GenerationDiagnosticCodes.UnclassifiedReportValue, member);
        }
    }

    void Safe(bool safe, ReportMember member)
    {
        if (!safe)
        {
            Refuse(GenerationDiagnosticCodes.UnsafeReportValue, member);
        }
    }

    void Refuse(string code, ReportMember member) => _refusals.Add(Refusal(code, member.Name, member.FactId));

    readonly record struct ReportMember(string Name, string? FactId = null)
    {
        public static implicit operator ReportMember(string name) => new(name);

        public ReportMember Child(string name) => new($"{Name}.{name}", FactId);
    }
}
