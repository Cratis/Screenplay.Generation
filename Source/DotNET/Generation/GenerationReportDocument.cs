// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using static Cratis.Screenplay.Generation.GenerationReportCanonicalJson;

namespace Cratis.Screenplay.Generation;

static class GenerationReportDocumentMapping
{
    static readonly Comparer<byte[]> _entryOrder = Comparer<byte[]>.Create((left, right) => left.AsSpan().SequenceCompareTo(right));

    public static GenerationReport Canonicalize(GenerationReport report) => report with
    {
        Adapters = Entries(
            report.Adapters.Select(adapter => adapter with
            {
                ProbeEvidence = Entries(adapter.ProbeEvidence, ProbeEvidence, probe => probe.ApiCapability, probe => probe.Subject)
            }),
            Adapter,
            adapter => adapter.Id,
            adapter => adapter.Version),
        Facts = [.. report.Facts.Select(Canonicalize).OrderBy(fact => fact.Id, StringComparer.Ordinal)],
        Meaning = GenerationReportMeaningSchema.Canonicalize(report.Meaning),
        Observations = Entries(report.Observations.Select(Canonicalize), observation => Observation(observation, true), observation => observation.Id),
        Omissions = [.. report.Omissions.OrderBy(omission => omission.Id, StringComparer.Ordinal)],
        Projects = [.. report.Projects.DistinctBy(project => project.Id, StringComparer.Ordinal).OrderBy(project => project.Id, StringComparer.Ordinal)],
        Rules =
        [
            .. report.Rules.Select(Canonicalize)
                .DistinctBy(rule => (rule.Id, rule.Version))
                .OrderBy(rule => rule.Id, StringComparer.Ordinal)
                .ThenBy(rule => rule.Version, StringComparer.Ordinal)
        ]
    };

    public static GenerationReportRule Canonicalize(GenerationReportRule rule) => rule with
    {
        Inputs = Strings(rule.Inputs),
        Outputs = Strings(rule.Outputs)
    };

    public static GenerationReportObservation Canonicalize(GenerationReportObservation observation) => observation with
    {
        Facts = Strings(observation.Facts),
        Lineage = observation.Lineage is { } lineage
            ? lineage with { Inputs = Strings(lineage.Inputs), Evidence = Entries(lineage.Evidence, Evidence) }
            : null
    };

    public static Value Report(GenerationReport report, GenerationReportFormat format) => Object(
        ("adapters", Array(report.Adapters, Adapter)),
        ("facts", Array(report.Facts, Fact)),
        ("fingerprints", Object(
            ("generatedSource", format.HasGeneratedSource ? Fingerprint(report.Fingerprints.GeneratedSource) : null),
            ("realization", Fingerprint(report.Fingerprints.Realization)),
            ("semantic", report.Fingerprints.Semantic is { } semantic ? Fingerprint(semantic) : null))),
        ("linkBasis", format.LinkBasis is { } basis ? StringLiteral(basis) : null),
        ("meaning", report.Fingerprints.Semantic is null ? null : Meaning(report)),
        ("observations", Array(report.Observations, observation => Observation(observation, true))),
        ("omissions", report.Fingerprints.Semantic is null ? null : Array(report.Omissions, Omission)),
        ("projects", Array(report.Projects, Project)),
        ("rules", Array(report.Rules, Rule)),
        ("schema", StringLiteral(report.Schema)),
        ("schemaVersion", StringLiteral(format.SchemaVersion)));

    public static Value Meaning(GenerationReport report) => Array(report.Meaning, entry => Meaning(entry, true));

    public static Value MeaningContent(GenerationReportMeaning entry) => Meaning(entry, false);

    public static Value Realization(GenerationReport report) => Object(
        ("adapters", Array(report.Adapters, Adapter)),
        ("facts", Array(report.Facts, Fact)),
        ("observations", Array(report.Observations, observation => Observation(observation, true))),
        ("projects", Array(report.Projects, Project)),
        ("rules", Array(report.Rules, Rule)));

    public static Value ObservationContent(GenerationReportObservation observation) => Observation(observation, false);

    static Value Meaning(GenerationReportMeaning entry, bool includeId) => Object(
        ("id", includeId ? StringLiteral(entry.Id) : null),
        ("kind", StringLiteral(entry.Kind)),
        ("sliceKind", entry.SliceKind is { } kind ? StringLiteral(kind) : null),
        ("definition", MeaningValue(entry.Definition)));

    static GenerationReportFact Canonicalize(GenerationReportFact fact) => fact with
    {
        Inputs = Strings(fact.Inputs),
        LineageEvidence = Entries(fact.LineageEvidence, Evidence),
        RealizationFiles = Strings(fact.RealizationFiles)
    };

    static ImmutableArray<string> Strings(ImmutableArray<string> values) =>
        [.. values.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)];

    static ImmutableArray<T> Entries<T>(
        IEnumerable<T> values,
        Func<T, Value> map,
        Func<T, string?>? first = null,
        Func<T, string?>? second = null)
    {
        var ordered = values.Select(entry => (Entry: entry, Bytes: Encode(map(entry))))
            .OrderBy(entry => first?.Invoke(entry.Entry), StringComparer.Ordinal)
            .ThenBy(entry => second?.Invoke(entry.Entry), StringComparer.Ordinal)
            .ThenBy(entry => entry.Bytes, _entryOrder);
        var distinct = ImmutableArray.CreateBuilder<T>();
        byte[]? previous = null;
        foreach (var (entry, bytes) in ordered)
        {
            if (previous is null || !bytes.AsSpan().SequenceEqual(previous))
            {
                distinct.Add(entry);
                previous = bytes;
            }
        }

        return distinct.ToImmutable();
    }

    static Value Omission(GenerationReportOmission omission) => Object(
        ("declaration", StringLiteral(omission.Declaration)),
        ("id", StringLiteral(omission.Id)),
        ("kind", StringLiteral(omission.Kind)),
        ("part", omission.Part is { } part ? StringLiteral(part) : null));

    static Value Adapter(GenerationReportAdapter adapter) => Object(
        ("id", StringLiteral(adapter.Id)),
        ("version", StringLiteral(adapter.Version)),
        ("sourceLanguage", EnumValue(adapter.SourceLanguage)),
        ("category", EnumValue(adapter.Category)),
        ("considered", Boolean(adapter.Considered)),
        ("probed", Boolean(adapter.Probed)),
        ("executed", Boolean(adapter.Executed)),
        ("outcome", EnumValue(adapter.Outcome)),
        ("disposition", EnumValue(adapter.Disposition)),
        ("probeEvidence", Array(adapter.ProbeEvidence, ProbeEvidence)));

    static Value ProbeEvidence(GenerationReportProbeEvidence probe) => Object(
        ("apiCapability", probe.ApiCapability is { } capability ? StringLiteral(capability) : null),
        ("subject", probe.Subject is { } subject ? StringLiteral(subject) : null),
        ("source", Source(probe.Source)));

    static Value Rule(GenerationReportRule rule) => Object(
        ("id", StringLiteral(rule.Id)),
        ("version", StringLiteral(rule.Version)),
        ("inputs", Array(rule.Inputs, StringLiteral)),
        ("outputs", Array(rule.Outputs, StringLiteral)));

    static Value Fact(GenerationReportFact fact) => Object(
        ("id", StringLiteral(fact.Id)),
        ("subject", StringLiteral(fact.Subject)),
        ("family", StringLiteral(fact.Family)),
        ("origin", EnumValue(fact.Origin)),
        ("purpose", EnumValue(fact.Purpose)),
        ("disposition", EnumValue(fact.Disposition)),
        ("meaning", fact.Meaning is { } meaning ? StringLiteral(meaning) : null),
        ("omission", fact.Omission is { } omission ? StringLiteral(omission) : null),
        ("producer", Producer(fact.Producer)),
        ("evidence", Evidence(fact.Evidence)),
        ("inputs", fact.Origin == GenerationReportFactOrigin.Derived ? Array(fact.Inputs, StringLiteral) : null),
        ("lineageEvidence", fact.Origin == GenerationReportFactOrigin.Derived ? Array(fact.LineageEvidence, Evidence) : null),
        ("realizationFiles", Array(fact.RealizationFiles, StringLiteral)));

    static Value Producer(GenerationReportProducerReference producer) => Object(
        ("adapter", producer.Adapter is { } adapter ? Identity(adapter) : null),
        ("rule", producer.Rule is { } rule ? Identity(rule) : null),
        ("stage", producer.Stage is { } stage ? EnumValue(stage) : null));

    static Value Identity(GenerationReportIdentity identity) => Object(("id", StringLiteral(identity.Id)), ("version", StringLiteral(identity.Version)));

    static Value Evidence(GenerationReportEvidence evidence) => Object(
        ("adapter", Identity(evidence.Adapter)),
        ("strength", EnumValue(evidence.Strength)),
        ("source", Source(evidence.Source)));

    static Value? Source(GenerationReportSourceRange? source) => source is null ? null : Object(
        ("document", EnumValue(source.Document)),
        ("file", source.File is { } file ? Object(("project", StringLiteral(file.Project)), ("path", StringLiteral(file.Path))) : null),
        ("startLine", Integer(source.StartLine)),
        ("startColumn", Integer(source.StartColumn)),
        ("endLine", Integer(source.EndLine)),
        ("endColumn", Integer(source.EndColumn)));

    static Value Observation(GenerationReportObservation observation, bool includeId) => Object(
        ("id", includeId ? StringLiteral(observation.Id) : null),
        ("code", StringLiteral(observation.Code)),
        ("severity", EnumValue(observation.Severity)),
        ("outcome", observation.Outcome is { } outcome ? EnumValue(outcome) : null),
        ("purpose", EnumValue(observation.Purpose)),
        ("category", EnumValue(observation.Category)),
        ("disposition", EnumValue(observation.Disposition)),
        ("producer", Producer(observation.Producer)),
        ("facts", Array(observation.Facts, StringLiteral)),
        ("lineage", observation.Lineage is { } lineage ? Lineage(lineage) : null),
        ("subject", observation.Subject is { } subject ? StringLiteral(subject) : null),
        ("source", Source(observation.Source)));

    static Value Lineage(GenerationReportLineage lineage) => Object(
        ("rule", Identity(lineage.Rule)),
        ("inputs", Array(lineage.Inputs, StringLiteral)),
        ("evidence", Array(lineage.Evidence, Evidence)));

    static Value Project(GenerationReportProject project) => Object(("id", StringLiteral(project.Id)));

    static Value Fingerprint(GenerationReportFingerprint fingerprint) => Object(
        ("algorithm", StringLiteral(fingerprint.Algorithm)),
        ("version", Integer(fingerprint.Version)),
        ("value", StringLiteral(fingerprint.Value)));
}
