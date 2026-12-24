// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using Cratis.Screenplay.Syntax;

namespace Cratis.Screenplay.Generation;

static class GenerationReportProjector
{
    public const string SemanticAlgorithm = "meaning-jcs-sha256";
    public const int RealizationVersion = 2;

    const string SemanticPrefix = "cratis.screenplay.generation.meaning/1\n";
    const string RealizationAlgorithm = "realization-jcs-sha256";
    const string SourceAlgorithm = "play-utf8-sha256";
    const string RealizationPrefix = "cratis.screenplay.generation.realization/2\n";

    static readonly GenerationReportProducer _producer = new()
    {
        Generation = Version(typeof(ScreenplayDefinitionGenerator).Assembly),
        Screenplay = Version(typeof(ApplicationSyntax).Assembly)
    };

    public static GenerationReportResult Project(GenerationRun run)
    {
        var adapterRun = run.Definition.AdapterRun!;
        var derivation = adapterRun.Derivation!;
        var refusals = ImmutableArray.CreateBuilder<GenerationDiagnostic>();
        var (meaning, ids, omissions, hasInvalidIdentifier) = run.IsVerified
            ? GenerationReportMeaningProjector.Project(run.Definition.Application)
            : ([], new Dictionary<object, string>(), [], false);
        var facts = Roster(adapterRun, derivation, new(run, ids), refusals);
        var entries = Observations(run, adapterRun, derivation, facts);
        ImmutableArray<GenerationReportObservation> observations = [.. entries.Select(entry => entry.Observation)];
        RequireExplainedPartialLowering(adapterRun, derivation, observations, refusals);
        if (hasInvalidIdentifier)
        {
            refusals.Add(GenerationReportValidator.Refusal(GenerationDiagnosticCodes.UnsafeReportValue, "meaning.id"));
        }

        var report = new GenerationReport
        {
            Adapters = [.. adapterRun.Adapters.Select(Adapter)],
            Facts = facts,
            Meaning = meaning,
            Omissions = omissions,
            Rules = [.. derivation.Rules.Select(Rule)],
            Observations = observations,
            Fingerprints = new()
            {
                GeneratedSource = Placeholder(SourceAlgorithm),
                Realization = Placeholder(RealizationAlgorithm, RealizationVersion),
                Semantic = run.IsVerified ? Placeholder(SemanticAlgorithm) : null
            }
        };
        report = report with { Projects = [.. Projects(report)] };
        refusals.AddRange(GenerationReportValidator.Validate(report));
        var result = new GenerationReportResult { Definition = run.Definition, Producer = _producer };
        if (refusals.Count > 0)
        {
            return result with { Refusals = AdapterRunCanonicalizer.Diagnostics(refusals) };
        }

        report = GenerationReportDocumentMapping.Canonicalize(report);
        var realization = GenerationReportCanonicalJson.Encode(GenerationReportDocumentMapping.Realization(report), RealizationPrefix);
        report = report with
        {
            Fingerprints = new()
            {
                GeneratedSource = Fingerprint(SourceAlgorithm, Encoding.UTF8.GetBytes(run.Definition.Source)),
                Realization = Fingerprint(RealizationAlgorithm, realization, RealizationVersion),
                Semantic = run.IsVerified
                    ? Fingerprint(SemanticAlgorithm, GenerationReportCanonicalJson.Encode(GenerationReportDocumentMapping.Meaning(report), SemanticPrefix))
                    : null
            }
        };
        var bytes = GenerationReportWriter.Write(report);
        return result with
        {
            Report = report,
            CanonicalBytes = bytes,
            ReportBytes = Fingerprint("report-sha256", bytes.AsSpan()),
            Presentation =
            [
                .. entries.Select(entry => new GenerationReportMessage { ObservationId = entry.Observation.Id, Message = entry.Message })
                    .Distinct()
                    .OrderBy(message => message.ObservationId, StringComparer.Ordinal)
                    .ThenBy(message => message.Message, StringComparer.Ordinal)
            ]
        };
    }

    static ImmutableArray<GenerationReportFact> Roster(
        AdapterRunSnapshot run,
        GenerationDerivationSnapshot derivation,
        GenerationReportMeaningLinks links,
        ImmutableArray<GenerationDiagnostic>.Builder refusals)
    {
        var contributors = run.Adapters
            .Where(record => record.Execution is AdapterExecutionCompleted)
            .SelectMany(record => ((AdapterExecutionCompleted)record.Execution).Contribution.Facts
                .DistinctBy(fact => fact.Id.Value, StringComparer.Ordinal)
                .Select(fact => (fact.Id.Value, record.Descriptor.Identity)))
            .ToLookup(entry => entry.Value, entry => entry.Identity, StringComparer.Ordinal);
        return
        [
            .. run.Facts.Select(record => Fact(record, DirectProducer(record.Fact, contributors[record.Fact.Id.Value], refusals), GenerationReportFactOrigin.Direct, links, refusals)),
            .. derivation.Facts.Select(record => Fact(record, new() { Rule = Identity(record.Lineage!.Producer) }, GenerationReportFactOrigin.Derived, links, refusals))
        ];
    }

    static void RequireExplainedPartialLowering(
        AdapterRunSnapshot run,
        GenerationDerivationSnapshot derivation,
        ImmutableArray<GenerationReportObservation> observations,
        ImmutableArray<GenerationDiagnostic>.Builder refusals)
    {
        var explained = observations
            .Where(observation => observation.Outcome == GenerationDiagnosticOutcome.Unsupported)
            .SelectMany(observation => observation.Facts)
            .ToHashSet(StringComparer.Ordinal);
        refusals.AddRange(run.Facts.Concat(derivation.Facts)
            .Where(record => record.Disposition == GenerationFactDisposition.PartiallyLowered && !explained.Contains(record.Fact.Id.Value))
            .Select(record => GenerationReportValidator.Refusal(GenerationDiagnosticCodes.UnresolvedReportLink, "facts.disposition", record.Fact.Id.Value)));
    }

    static GenerationReportProducerReference DirectProducer(
        GenerationFact fact,
        IEnumerable<AdapterIdentity> contributors,
        ImmutableArray<GenerationDiagnostic>.Builder refusals)
    {
        var matches = contributors.Take(2).ToArray();
        if (matches.Length != 1)
        {
            var code = matches.Length == 0 ? GenerationDiagnosticCodes.UnresolvedReportLink : GenerationDiagnosticCodes.DuplicateReportIdentity;
            refusals.Add(GenerationReportValidator.Refusal(code, "facts.producer", fact.Id.Value));
        }

        // Retain a valid producer shape for validation of the other members on refused facts.
        return new() { Adapter = Identity(matches.FirstOrDefault() ?? fact.Evidence.Adapter) };
    }

    static GenerationReportFact Fact(
        GenerationFactRecord record,
        GenerationReportProducerReference producer,
        GenerationReportFactOrigin origin,
        GenerationReportMeaningLinks links,
        ImmutableArray<GenerationDiagnostic>.Builder refusals)
    {
        var fact = record.Fact;
        var family = GenerationReportFactFamilies.For(fact);
        if (family is null)
        {
            refusals.Add(GenerationReportValidator.Refusal(GenerationDiagnosticCodes.UnclassifiedReportValue, "facts.family", fact.Id.Value));
        }

        var meaning = links.For(record);
        if (meaning.Length > 1)
        {
            refusals.Add(GenerationReportValidator.Refusal(GenerationDiagnosticCodes.DuplicateReportIdentity, "facts.meaning", fact.Id.Value));
        }

        return new()
        {
            Id = fact.Id.Value,
            Meaning = meaning.FirstOrDefault(),
            Subject = fact.Subject.Value,
            Family = family?.Family ?? "unknown",
            Purpose = family?.Purpose ?? GenerationReportPurpose.Uncertain,
            Disposition = GenerationReportFactFamilies.For(record.Disposition),
            Origin = origin,
            Producer = producer,
            Evidence = Evidence(fact.Evidence),
            Inputs = record.Lineage is { } lineage ? Ids(lineage.Inputs) : [],
            LineageEvidence = record.Lineage is { } derived ? [.. derived.Evidence.Select(Evidence)] : [],
            RealizationFiles = [.. RealizationFiles(fact)]
        };
    }

    static IEnumerable<string> RealizationFiles(GenerationFact fact) => fact switch
    {
        ArtifactFact { Definition.File: { } file } => [file],
        ArtifactDeclarationFact { Definition.File: { } file } => [file],
        ConceptValidationRuleFact { Definition.ImplementationFile: { } file } => [file],
        ValidatorDeclarationFact declaration => declaration.Definition.Rules.Select(rule => rule.ImplementationFile).OfType<string>(),
        _ => []
    };

    static GenerationReportAdapter Adapter(AdapterRunRecord record) => new()
    {
        Id = record.Descriptor.Identity.Id,
        Version = record.Descriptor.Identity.Version,
        SourceLanguage = record.Descriptor.SourceLanguage,
        Category = record.Descriptor.Category,
        Considered = record.Considered,
        Probed = record.Probed,
        Executed = record.Executed,
        Outcome = record.Disposition,
        Disposition = record.Disposition switch
        {
            AdapterRunDisposition.Admitted or AdapterRunDisposition.NotApplicable => GenerationReportDisposition.ReportOnly,
            AdapterRunDisposition.Blocked or AdapterRunDisposition.NotExecuted or AdapterRunDisposition.ExecutionFailed => GenerationReportDisposition.NotRepresented,
            AdapterRunDisposition.ContributionRejected or AdapterRunDisposition.RosterRejected => GenerationReportDisposition.Rejected,
            _ => GenerationReportDisposition.Unknown
        },
        ProbeEvidence =
        [
            .. record.Probe.Evidence.Select(probe => new GenerationReportProbeEvidence
            {
                ApiCapability = probe.ApiCapability?.Id,
                Subject = probe.Subject?.Value,
                Source = Source(probe.Source)
            })
        ]
    };

    static GenerationReportRule Rule(GenerationDerivationRuleRecord record) => new()
    {
        Id = record.Rule.Id,
        Version = record.Rule.Version,
        Inputs = Ids(record.Inputs),
        Outputs = Ids(record.Outputs)
    };

    static ImmutableArray<(GenerationReportObservation Observation, string Message)> Observations(
        GenerationRun run,
        AdapterRunSnapshot adapterRun,
        GenerationDerivationSnapshot derivation,
        ImmutableArray<GenerationReportFact> facts)
    {
        var sources = new ObservationSources(run, adapterRun, derivation);
        var purposes = facts.ToLookup(fact => fact.Id, fact => fact.Purpose, StringComparer.Ordinal);
        return
        [
            .. run.Definition.Diagnostics.GroupBy(MatchKey, StringComparer.Ordinal)
                .SelectMany(group =>
                {
                    var diagnostic = group.First();
                    return sources.Producers(group.Key).Select(origin =>
                        (WithId(Observation(diagnostic, origin, sources.Links(group.Key), purposes)), diagnostic.Message));
                }),
            .. AdmissionObservations(adapterRun)
        ];
    }

    static GenerationReportObservation Observation(
        GenerationDiagnostic diagnostic,
        ObservationOrigin origin,
        ImmutableArray<string> links,
        ILookup<string, GenerationReportPurpose> purposes)
    {
        var stage = origin.Producer.Stage;
        var operations = stage is GenerationReportStage.Probe or GenerationReportStage.Execution or GenerationReportStage.Host;
        var lineage = origin.KeepDetail && diagnostic.Lineage is { } detail ? Lineage(detail) : null;
        var facts = origin.KeepDetail ? links : [];
        return new()
        {
            Id = string.Empty,
            Code = diagnostic.Code,
            Severity = diagnostic.Severity,
            Outcome = diagnostic.Outcome,
            Purpose = operations ? GenerationReportPurpose.Operations : LinkedPurpose(facts, lineage, purposes),
            Category = operations ? GenerationReportCategory.Operations : GenerationReportCategory.Uncertainty,
            Disposition = ObservationDisposition(diagnostic.Outcome),
            Producer = origin.Producer,
            Facts = facts,
            Lineage = lineage,
            Subject = origin.KeepDetail ? diagnostic.Subject?.Value : null,
            Source = origin.KeepDetail ? Source(diagnostic.Source, stage == GenerationReportStage.Verification) : null
        };
    }

    static GenerationReportDisposition ObservationDisposition(GenerationDiagnosticOutcome? outcome) => outcome switch
    {
        GenerationDiagnosticOutcome.Conflict or GenerationDiagnosticOutcome.Unknown => GenerationReportDisposition.Unresolved,
        GenerationDiagnosticOutcome.Unsupported => GenerationReportDisposition.NotRepresented,
        _ => GenerationReportDisposition.ReportOnly
    };

    static GenerationReportPurpose LinkedPurpose(
        ImmutableArray<string> links,
        GenerationReportLineage? lineage,
        ILookup<string, GenerationReportPurpose> purposes)
    {
        var distinct = links.Concat(lineage?.Inputs ?? [])
            .SelectMany(id => purposes[id].DefaultIfEmpty(GenerationReportPurpose.Uncertain))
            .Distinct().Take(2).ToArray();
        return distinct.Length == 1 ? distinct[0] : GenerationReportPurpose.Uncertain;
    }

    static IEnumerable<(GenerationReportObservation Observation, string Message)> AdmissionObservations(AdapterRunSnapshot adapterRun) =>
        adapterRun.Adapters.SelectMany(record => record.Execution is AdapterExecutionRejected rejected
            ? rejected.AdmissionDiagnostics.Select(diagnostic => (WithId(new GenerationReportObservation
            {
                Id = string.Empty,
                Code = "admission." + GenerationReportCanonicalJson.CamelCase(diagnostic.Code),
                Severity = GenerationDiagnosticSeverity.Error,
                Purpose = GenerationReportPurpose.Operations,
                Category = GenerationReportCategory.Operations,
                Disposition = GenerationReportDisposition.Rejected,
                Producer = new() { Adapter = Identity(record.Descriptor.Identity), Stage = GenerationReportStage.Admission }
            }), diagnostic.Message))
            : []);

    static GenerationReportObservation WithId(GenerationReportObservation observation)
    {
        var canonical = GenerationReportDocumentMapping.Canonicalize(observation);
        var bytes = GenerationReportCanonicalJson.Encode(GenerationReportDocumentMapping.ObservationContent(canonical));
        return canonical with { Id = Digest(bytes) };
    }

    static string MatchKey(GenerationDiagnostic diagnostic) => Canonical.Diagnostic(diagnostic with { Facts = [], Lineage = null });

    static IEnumerable<GenerationReportProject> Projects(GenerationReport report) =>
        report.Adapters.SelectMany(adapter => adapter.ProbeEvidence.Select(probe => probe.Source))
            .Concat(report.Facts.SelectMany(fact => fact.LineageEvidence.Select(evidence => evidence.Source).Append(fact.Evidence.Source)))
            .Concat(report.Observations.SelectMany(observation => (observation.Lineage?.Evidence ?? []).Select(evidence => evidence.Source).Append(observation.Source)))
            .Select(range => range?.File?.Project)
            .OfType<string>()
            .Distinct(StringComparer.Ordinal)
            .Select(project => new GenerationReportProject { Id = project });

    static GenerationReportEvidence Evidence(Evidence evidence) => new()
    {
        Adapter = Identity(evidence.Adapter),
        Strength = evidence.Strength,
        Source = Source(evidence.Source)
    };

    static GenerationReportSourceRange? Source(SourceRange? source, bool generated = false) =>
        source is null || !GenerationReportValidator.HasCoordinates(source.StartLine, source.StartColumn, source.EndLine, source.EndColumn)
            ? null
            : new()
            {
                Document = generated ? GenerationReportDocument.Generated : GenerationReportDocument.Authored,
                File = !generated && source.FileIdentity is { } file ? new() { Project = file.Project, Path = file.Path } : null,
                StartLine = source.StartLine,
                StartColumn = source.StartColumn,
                EndLine = source.EndLine,
                EndColumn = source.EndColumn
            };

    static GenerationReportLineage Lineage(GenerationFactLineage lineage) => new()
    {
        Rule = Identity(lineage.Producer),
        Inputs = Ids(lineage.Inputs),
        Evidence = [.. lineage.Evidence.Select(Evidence)]
    };

    static ImmutableArray<string> Ids(IEnumerable<FactId> ids) => [.. ids.Select(id => id.Value)];

    static GenerationReportIdentity Identity(AdapterIdentity identity) => new() { Id = identity.Id, Version = identity.Version };

    static GenerationReportIdentity Identity(GenerationDerivationRuleIdentity identity) => new() { Id = identity.Id, Version = identity.Version };

    static GenerationReportFingerprint Placeholder(string algorithm, int version = 1) => new() { Algorithm = algorithm, Version = version, Value = new('0', 64) };

    static GenerationReportFingerprint Fingerprint(string algorithm, ReadOnlySpan<byte> bytes, int version = 1) => new()
    {
        Algorithm = algorithm,
        Version = version,
        Value = Digest(bytes)
    };

    static string Digest(ReadOnlySpan<byte> bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

    static string Version(Assembly assembly) => assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+', 2)[0]
        ?? assembly.GetName().Version?.ToString(3)
        ?? "0.0.0";

    sealed record ObservationOrigin(GenerationReportProducerReference Producer, bool KeepDetail = true);

    sealed class ObservationSources(GenerationRun run, AdapterRunSnapshot adapterRun, GenerationDerivationSnapshot derivation)
    {
        readonly ILookup<string, ObservationOrigin> _adapters = adapterRun.Adapters
            .SelectMany(AdapterOrigins).ToLookup(origin => origin.Key, origin => origin.Origin, StringComparer.Ordinal);
        readonly ILookup<string, GenerationDerivationRuleRecord> _rules = derivation.Rules
            .SelectMany(rule => Keys(rule.Diagnostics).Select(key => (Key: key, Rule: rule)))
            .ToLookup(entry => entry.Key, entry => entry.Rule, StringComparer.Ordinal);
        readonly ILookup<string, FactId> _links = run.Definition.Diagnostics.Concat(adapterRun.Diagnostics)
            .Concat(adapterRun.Facts.Concat(derivation.Facts).SelectMany(fact => fact.Diagnostics))
            .Concat(derivation.Rules.SelectMany(rule => rule.Diagnostics))
            .SelectMany(diagnostic => diagnostic.Facts.Select(fact => (Key: MatchKey(diagnostic), Fact: fact)))
            .ToLookup(entry => entry.Key, entry => entry.Fact, StringComparer.Ordinal);
        readonly Dictionary<string, GenerationReportStage> _pipeline = Pipeline(run);

        public IEnumerable<ObservationOrigin> Producers(string key)
        {
            if (_adapters.Contains(key))
            {
                return _adapters[key];
            }

            if (_rules.Contains(key))
            {
                return _rules[key].Select(rule => new ObservationOrigin(new() { Rule = Identity(rule.Rule) }));
            }

            return [new(new() { Stage = _pipeline.GetValueOrDefault(key, GenerationReportStage.Host) })];
        }

        public ImmutableArray<string> Links(string key) => Ids(_links[key]);

        static IEnumerable<(string Key, ObservationOrigin Origin)> AdapterOrigins(AdapterRunRecord record)
        {
            var probe = record.Probe is AdapterProbeBlocked blocked ? blocked.Diagnostics : [];
            var contribution = record.Execution is AdapterExecutionCompleted completed ? completed.Contribution.Diagnostics : [];

            // Completed executions carry a copy of the contribution diagnostics.
            var stages = AtStage(probe, GenerationReportStage.Probe)
                .Concat(AtStage(contribution, GenerationReportStage.Contribution))
                .Concat(AtStage(record.Execution.Diagnostics, GenerationReportStage.Execution));
            return stages.DistinctBy(entry => entry.Key, StringComparer.Ordinal)
                .Select(entry => (entry.Key, new ObservationOrigin(
                    new() { Adapter = Identity(record.Descriptor.Identity), Stage = entry.Stage },
                    record.Disposition == AdapterRunDisposition.Admitted)));
        }

        static Dictionary<string, GenerationReportStage> Pipeline(GenerationRun run) =>
            AtStage(run.ResolutionDiagnostics, GenerationReportStage.Resolution)
                .Concat(AtStage(run.LoweringDiagnostics, GenerationReportStage.Lowering))
                .Concat(AtStage(run.VerificationDiagnostics, GenerationReportStage.Verification))
                .Concat(AtStage(run.DispositionDiagnostics, GenerationReportStage.Disposition))
                .DistinctBy(entry => entry.Key, StringComparer.Ordinal)
                .ToDictionary(entry => entry.Key, entry => entry.Stage, StringComparer.Ordinal);

        static IEnumerable<(string Key, GenerationReportStage Stage)> AtStage(IEnumerable<GenerationDiagnostic> diagnostics, GenerationReportStage stage) =>
            Keys(diagnostics).Select(key => (key, stage));

        static IEnumerable<string> Keys(IEnumerable<GenerationDiagnostic> diagnostics) => diagnostics.Select(MatchKey).Distinct(StringComparer.Ordinal);
    }
}
