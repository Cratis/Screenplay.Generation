// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text;
using System.Text.Json;

namespace Cratis.Screenplay.Generation.for_GenerationReport.given;

public class a_report_fixture : for_ScreenplayDefinitionGenerator.given.snapshot_omissions
{
    protected static readonly ScreenplayGenerationOptions Options = new() { Domain = "Banking" };
    protected static readonly GenerationDiagnostic ContributionNote = new()
    {
        Code = "TEST0001",
        Severity = GenerationDiagnosticSeverity.Warning,
        Message = "note"
    };

    protected GenerationReportResult Report(AdapterRunSnapshot snapshot) => Generator.GenerateReport(snapshot, Options, new());

    protected AdapterRunSnapshot Realized(string id = "legacy-1", int line = 5) => Snapshot(Completed(
        Adapter,
        [.. Event("AccountOpened", "Open"), .. LegacyDocument(id, Document, line)],
        [ContributionNote with { Facts = [new FactId { Value = "event:AccountOpened" }] }]));

    protected AdapterRunSnapshot WithFacts(params GenerationFact[] facts) => Snapshot(Completed(Adapter, facts));

    protected static AdapterRunRecord NonCompleted(string id, AdapterProbeResult probe, AdapterExecutionResult execution, AdapterRunDisposition disposition) => new()
    {
        Considered = true,
        Probed = probe is not AdapterProbeNotRun,
        Executed = execution is not AdapterExecutionNotRun,
        Descriptor = new()
        {
            Identity = new() { Id = id, Version = "1.0.0" },
            SourceLanguage = AdapterSourceLanguage.SourceIndependent,
            Category = AdapterCategory.ApplicationFramework
        },
        Probe = probe,
        Execution = execution,
        Disposition = disposition
    };

    protected GenerationFact[] AllKinds(ArtifactKind? fileKind = null) =>
    [
        .. Enumeration("Open", "Closed"),
        Validation("rule:status", SubjectOf("Concepts.Status"), "valid-status", "BeValidStatus", "Status is invalid"),
        new ArtifactFact
        {
            Id = new() { Value = "type:Contact" },
            Subject = SubjectOf("Contact"),
            Evidence = EvidenceAt("Contact.cs", 1),
            Definition = new()
            {
                Key = new() { Kind = ArtifactKind.CompositeType, Subject = SubjectOf("Contact") },
                Name = "Contact",
                Properties = [Property("email", "String")]
            }
        },
        .. Artifact(ArtifactKind.Command, "Register", "Register", GenerationSliceKind.StateChange, 1, fileKind == ArtifactKind.Command ? "Register.cs" : null, "Registers the account", Property("owner", "String")),
        .. Artifact(ArtifactKind.Event, "Registered", "Register", GenerationSliceKind.StateChange, 2, properties: [Property("contact", "Contact", SubjectOf("Contact"))]),
        .. Artifact(ArtifactKind.ReadModel, "Account", "View", GenerationSliceKind.StateView, 3, properties: [Property("owner", "String")]),
        .. Artifact(ArtifactKind.Query, "GetAccount", "View", GenerationSliceKind.StateView, 4, fileKind == ArtifactKind.Query ? "GetAccount.cs" : null, properties: [Property("owner", "String")]),
        .. Artifact(ArtifactKind.Reducer, "UpdateAccount", "View", GenerationSliceKind.StateView, 5, fileKind == ArtifactKind.Reducer ? "UpdateAccount.cs" : null),
        Relation(RelationshipKind.Produces, "Register", "Registered"),
        Relation(RelationshipKind.Reads, "Register", "Account", sourceMember: "owner"),
        Relation(RelationshipKind.Returns, "GetAccount", "Account"),
        Relation(RelationshipKind.Builds, "UpdateAccount", "Account"),
        Relation(RelationshipKind.Consumes, "UpdateAccount", "Registered"),
        .. RegistrationScenario(),
        .. RegistrationValidation()
    ];

    protected GenerationFact[] Enumeration(params string[] values)
    {
        var (subject, facts) = Concept("Status", GenerationPrimitiveKind.Text);
        var representation = (ConceptRepresentationFact)facts[1];
        return
        [
            facts[0],
            representation with
            {
                Definition = new() { Concept = subject, Kind = ConceptRepresentationKind.Enumeration, EnumerationValues = values, EnumerationNumbers = [2, 7] }
            }
        ];
    }

    protected static JsonElement Meaning(GenerationReportResult result)
    {
        using var document = JsonDocument.Parse(Json(result));
        return document.RootElement.GetProperty("meaning").Clone();
    }

    protected static Dictionary<string, string?> Links(GenerationReportResult result)
    {
        using var document = JsonDocument.Parse(Json(result));
        return document.RootElement.GetProperty("facts").EnumerateArray().ToDictionary(
            fact => fact.GetProperty("id").GetString()!,
            fact => fact.TryGetProperty("meaning", out var meaning) ? meaning.GetString() : null,
            StringComparer.Ordinal);
    }

    protected static string? Semantic(GenerationReportResult result)
    {
        using var document = JsonDocument.Parse(Json(result));
        return document.RootElement.GetProperty("fingerprints").GetProperty("semantic").GetProperty("value").GetString();
    }

    GenerationFact[] RegistrationScenario()
    {
        var subject = SubjectOf("RegistrationScenario");
        var scenario = new SpecificationScenarioKey { Scenario = subject };
        var step = new SpecificationStepKey { Scenario = scenario, Index = 0 };
        var rejection = new SpecificationStepKey { Scenario = scenario, Index = 1 };
        var value = new SpecificationValueKey { Step = step, Path = ["owner"] };
        var command = new ArtifactKey { Subject = SubjectOf("Register"), Kind = ArtifactKind.Command };
        var evidence = EvidenceAt("RegistrationScenario.cs", 1);
        return
        [
            new SpecificationScenarioFact
            {
                Id = new() { Value = "spec:registration" }, Subject = subject, Evidence = evidence,
                Definition = new() { Key = scenario, Name = "Registration", TargetArtifact = command, Steps = [step, rejection] }
            },
            new SpecificationStepFact
            {
                Id = new() { Value = "spec:registration:when" }, Subject = SubjectOf("RegistrationScenario/step"), Evidence = evidence,
                Definition = new() { Key = step, Phase = SpecificationStepPhase.When, Kind = SpecificationStepKind.Command, Artifact = command, Values = [value] }
            },
            new SpecificationStepFact
            {
                Id = new() { Value = "spec:registration:then" }, Subject = SubjectOf("RegistrationScenario/rejection"), Evidence = evidence,
                Definition = new() { Key = rejection, Phase = SpecificationStepPhase.Then, Kind = SpecificationStepKind.Error, ErrorMessage = "Already registered" }
            },
            new SpecificationValueFact
            {
                Id = new() { Value = "spec:registration:owner" }, Subject = SubjectOf("RegistrationScenario/value"), Evidence = evidence,
                Definition = new() { Key = value, Kind = SpecificationValueKind.Text, Scalar = "Ada" }
            }
        ];
    }

    GenerationFact[] RegistrationValidation()
    {
        var target = new ArtifactKey { Kind = ArtifactKind.Command, Subject = SubjectOf("Register") };
        var validator = SubjectOf("RegisterValidator");
        var method = SubjectOf("RegisterHandler.Handle");
        var evidence = EvidenceAt("RegisterValidator.cs", 1);
        return
        [
            new ValidatorDeclarationFact
            {
                Id = new() { Value = "validator:register" }, Subject = validator, Evidence = evidence,
                Definition = new()
                {
                    Validator = validator,
                    Library = "fluentvalidation",
                    Visibility = "public",
                    Rules = [new() { RuleIdentity = "valid-owner", Member = "owner", Kind = ValidatorRuleKind.NamedPredicate, Predicate = "BeValidOwner", Message = "Owner is invalid" }]
                }
            },
            new ValidatorApplicabilityFact
            {
                Id = new() { Value = "validator:register:applicability" }, Subject = validator, Evidence = evidence,
                Definition = new() { Target = target, Validator = validator }
            },
            new EntryPointFact
            {
                Id = new() { Value = "validator:register:entry" }, Subject = method, Evidence = evidence,
                Definition = new() { Artifact = target, Method = method }
            },
            new ValidationActivationFact
            {
                Id = new() { Value = "validator:register:activation" }, Subject = method, Evidence = evidence,
                Definition = new() { EntryPoint = method, Library = "fluentvalidation", Visibilities = ["public"] }
            }
        ];
    }

    protected static string Json(GenerationReportResult result) => Encoding.UTF8.GetString(result.CanonicalBytes.AsSpan());

    protected static (GenerationReportFingerprints? Embedded, GenerationReportFingerprint? Detached) Fingerprints(GenerationReportResult result) =>
        (result.Report?.Fingerprints, result.ReportBytes);
}
