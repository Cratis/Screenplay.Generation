---
title: Realization and provenance report (design proposal)
description: Proposed wire schema, canonical serialization, fingerprints and compatibility policy for the deterministic realization report tracked in Screenplay.Generation#24.
---

This page proposes a design for review. Nothing in it is implemented yet. It covers issue #24 and is meant to be approved by the owner before any report code is written, because the report publishes a wire schema. Every type marked **proposed** does not exist yet. Every other type or file it names exists on `main`.

## Purpose and non-goals

The report is a **one-way projection of one generation run**. It takes a frozen `AdapterRunSnapshot`, runs the same resolve, lower and verify pass that `ScreenplayDefinitionGenerator.Generate(AdapterRunSnapshot, ScreenplayGenerationOptions)` runs today, and projects the outcome into a versioned, canonical JSON document. The document says, for every admitted and derived fact, which part of it Screenplay represents, how it was realized in source, and what was lost, rejected or left uncertain.

Goals:

- Use a stable schema that the Generation package owns. It is independent of the shape of internal records.
- Produce byte-identical output for the same run, however the adapters, projects or facts were ordered.
- Version the semantic, realization, generated-source and report-byte fingerprints independently.
- Preserve the typed direct and derived fact links, complete source ranges, and producer provenance, without absolute paths or prose.

Non-goals:

- The report does not serialize `AdapterRunSnapshot`, `ResolvedApplicationGraph`, `GeneratedScreenplayDefinition`, `ApplicationSyntax`, or the internal `Canonical` and `Structural` key strings. Those are implementation records, and the report is a separate wire model.
- It cannot be read back into a generation input. Ingesting and admitting evidence (#38) is a separate schema and code path.
- CLI rendering (text, JSON or a report file next to `.play` output) is out of scope. The CLI composes this fragment into its own provenance envelope.
- It carries no Screenplay #137, #167 or #139 requirement, attachment or envelope references in v1. They are added later only if their owner publishes an exact opaque envelope.
- The contributions-only overload `Generate(IEnumerable<AdapterContribution>, ...)` gets no report, because it has no adapter-run provenance.

## Inputs on main

| Input | Where | Used for |
| --- | --- | --- |
| Snapshot pass | `ScreenplayDefinitionGenerator.cs`: canonical adapters and admitted facts, then `DeriveAndResolve` (line 138), `lowerer.Lower` (139), compile and reprint check, `Dispose` (163) | The single pass that the report shares |
| Final fact dispositions | `GenerationFactRecord.Disposition` (`GenerationFactDisposition`), calculated by `GenerationFactDispositionCalculator` | The disposition dimension |
| Omission diagnostics | `GenerationOmissionReport.Diagnostics` (internal) | Observations for omitted facts |
| Typed fact links | `GenerationDiagnostic.Facts`, `GenerationDiagnostic.Lineage` (from #51 and PR #53) | Direct and derived observation links |
| Derivation lineage | `GenerationFactLineage` (`Producer`, `Inputs`, `Evidence`), `GenerationDerivationRuleRecord`, `GenerationDerivationSnapshot` | Derived-fact producers and inputs |
| Identities | `AdapterIdentity`, `FactId`, `SubjectId`, `SourceFileIdentity` (project and portable relative path), `GenerationDerivationRuleIdentity` | Stable keys |
| Evidence | `Evidence` (adapter, `EvidenceStrength`, `SourceRange`, `Explanation`) | Fact evidence (the explanation is excluded) |
| Adapter runs | `AdapterRunRecord` (`Considered`, `Probed`, `Executed`, `AdapterDescriptor`, `AdapterProbeResult`, `AdapterExecutionResult`, `AdapterRunDisposition`) | The operations section |
| Realization files | `ResolvedArtifactVariant.Files`, `ResolvedConceptValidationRuleVariant.ImplementationFiles` (PR #53); `ArtifactDefinition.File` | Realization links, excluded from meaning |
| Fact families | `GenerationFactCapability` (public enum, one member per fact family) | The wire name of each fact family |

## Public API sketch

All the new types are **proposed** and live in `Source/DotNET/Generation` (package `Cratis.Screenplay.Generation`, namespace `Cratis.Screenplay.Generation`):

```csharp
public sealed class ScreenplayDefinitionGenerator
{
    // Existing members unchanged.
    public GenerationReportResult GenerateReport(
        AdapterRunSnapshot snapshot,
        ScreenplayGenerationOptions options,
        GenerationReportOptions reportOptions);
}

public sealed record GenerationReportOptions;   // Reserved for additive options; v1 has none.

public sealed record GenerationReportResult
{
    public required GeneratedScreenplayDefinition Definition { get; init; } // Same value Generate(snapshot, options) returns.
    public GenerationReport? Report { get; init; }                          // null when emission was refused.
    public ImmutableArray<byte> CanonicalBytes { get; init; } = [];
    public GenerationReportFingerprint? ReportBytes { get; init; }          // Detached; never part of CanonicalBytes.
    public ImmutableArray<GenerationDiagnostic> Refusals { get; init; } = [];
    public ImmutableArray<GenerationReportMessage> Presentation { get; init; } = []; // Non-canonical prose keyed by observation id.
}

public static class GenerationReportWriter
{
    public static ImmutableArray<byte> Write(GenerationReport report);
}
```

The report DTOs (**proposed**) are `GenerationReport`, `GenerationReportProducer`, `GenerationReportFingerprints`, `GenerationReportFingerprint`, `GenerationReportProject`, `GenerationReportAdapter`, `GenerationReportProbeEvidence`, `GenerationReportRule`, `GenerationReportMeaning`, `GenerationReportFact`, `GenerationReportEvidence`, `GenerationReportSourceRange`, `GenerationReportFile`, `GenerationReportObservation`, `GenerationReportLineage` and `GenerationReportValue`. The enums are `GenerationReportPurpose`, `GenerationReportDisposition`, `GenerationReportCategory`, `GenerationReportFactOrigin` and `GenerationReportDocument`.

Design rules:

- **One pass.** Extract the body of the snapshot `Generate` into an internal run (graph, derivation, lowering result and coverage, printed source, verification diagnostics, final fact records, runner diagnostics). `Generate` returns the definition from that run. `GenerateReport` returns the same definition plus an internal projector's output. The pass is never re-run for the report.
- **Deeply immutable.** Use sealed records, `ImmutableArray<T>`, strings, integers and enums only. There is no `IReadOnlyList<T>` (`ResolvedApplicationGraph` uses it, but the report does not). Record `Equals` is not the equality contract, because `ImmutableArray` compares by reference. Two reports are equal when their `CanonicalBytes` are equal.
- **No reuse of Contracts records in the wire model.** `SourceRange.Path` is a host display path and `Evidence.Explanation` is prose, so the report defines its own `GenerationReportSourceRange` and `GenerationReportEvidence` that carry only canonical fields.
- **Generation, not Generation.Contracts.** Adapters do not construct reports. Keeping these types out of the adapter-facing Contracts package means that adapter packages do not take on a new compatibility surface. The report also needs the lowerer and the Screenplay compiler, and only Generation references `Cratis.Screenplay`.
- **Additive only.** Package validation compares against `0.16.0` (`Directory.Build.props`). A new method on a sealed class and new types are additive, so no `CompatibilitySuppressions.xml` entries are expected.
- **Refusal, not redaction.** Unsafe identities (see the serialization section) produce `Refusals` (new `GEN` codes, **proposed**, taking the next free numbers in `GenerationDiagnosticCodes`), a null `Report` and empty bytes. `Definition` is still returned unchanged, so refusing a report never changes `.play` output or `Definition.Diagnostics`.

## Report schema

The document has the following top-level members. They are listed here in canonical (sorted) order.

| Member | Type | Content |
| --- | --- | --- |
| `adapters` | array of adapter | Every `AdapterRunRecord`, whether considered, probed, executed or not |
| `facts` | array of fact | The normative roster: the final direct records plus derived records, each exactly once |
| `fingerprints` | object | `generatedSource`, `realization` and `semantic`, each a fingerprint object |
| `meaning` | array of meaning | Represented portable business semantics only |
| `observations` | array of observation | Diagnostics projected without prose |
| `producer` | object | `generation` and `screenplay` package versions, without `+build` metadata |
| `projects` | array of project | The distinct `SourceFileIdentity.Project` values that the report references |
| `rules` | array of rule | Every `GenerationDerivationRuleRecord` |
| `schema` | string | The constant `cratis.screenplay.generation.report` |
| `schemaVersion` | string | `"1.0"`, in `major.minor` form |

### Dimensions

Purpose, disposition and category are separate fields. None of them is computed from another, and the fact origin (`direct` or `derived`) is independent of all three.

- **purpose** (`businessMeaning`, `realization`, `operations`, `uncertain`) says what the entry is about.
- **disposition** (`represented`, `reportOnly`, `notRepresented`, `unresolved`, `rejected`) says what happened to the entry.
- **category** (`eventModelGap`, `realization`, `operations`, `uncertainty`) applies to observations only and says what kind of finding the observation is.

The fact purpose comes from the fact family. A proposed internal table is complete over the `GenerationFact` subtypes, and a reflection spec enforces that completeness:

| Purpose | Families (wire names are camelCase `GenerationFactCapability` members) |
| --- | --- |
| `businessMeaning` | `artifact`, `artifactPlacement`, `relationship`, `conceptRepresentation`, `conceptAttribute`, `conceptValidationRule`, `specificationScenario`, `specificationStep`, `specificationValue`, `backendScope`, `artifactDeclaration`, `artifactMemberDeclaration`, `typeUseBinding`, and `artifactMemberRole` when the role is `EventSourceIdentifier` (the same rule as the private `ContributesSyntax` in `GenerationFactDispositionCalculator.cs`) |
| `realization` | `artifactMemberTypeUse`, other `artifactMemberRole` roles, `artifactUsageDeclaration`, `methodArtifactUsage`, `entryPoint`, `methodExecutionClassification`, `methodFactSupport`, `declarationInputMemberDeclaration`, `declarationInputMemberTypeUse`, `entryPointInputTransfer`, `artifactSourcePlacementCandidate`, `typeUseBindingPolicy`, `typeUseCompatibilityProjection`, `artifactMemberRoleSelection`, `methodDeclarationExecution` |
| `uncertain` | `typeUseTargetOmitted`, `declarationInputMemberTargetOmitted`, `occurrenceOmissionDiagnostic`, `methodDiagnosticProjection` |

The disposition comes from existing values:

| Source value | Report disposition |
| --- | --- |
| `GenerationFactDisposition.Lowered` | `represented` |
| `GenerationFactDisposition.PartiallyLowered` | `represented`, with at least one linked observation that has outcome `unsupported` (the loss stays explicit) |
| `GenerationFactDisposition.ProvenanceOnly` | `reportOnly` |
| `GenerationFactDisposition.OmittedWithDiagnostic` | `notRepresented` |
| `GenerationFactDisposition.Conflicted` | `unresolved` |
| `GenerationFactDisposition.Unknown` | Refusal (it breaks an invariant after `Dispose`) |
| `AdapterRunDisposition.Admitted`, `NotApplicable` | `reportOnly` |
| `AdapterRunDisposition.Blocked`, `NotExecuted`, `ExecutionFailed` | `notRepresented` |
| `AdapterRunDisposition.ContributionRejected`, `RosterRejected` | `rejected` |
| Observation with outcome `conflict` or `unknown` | `unresolved` |
| Observation with outcome `unsupported` | `notRepresented` |
| Admission diagnostic (`AdapterExecutionRejected.AdmissionDiagnostics`) | `rejected` |
| Observation without an outcome | `reportOnly` |

An observation's category comes from a closed, versioned table that maps each diagnostic code to a category (**proposed**). Codes that are not in the table are classified as `uncertainty`. An observation is a **confirmed** `eventModelGap` only when all three of these hold: the table marks its code as `eventModelGap`, its outcome is `unsupported`, and every directly linked fact has purpose `businessMeaning`. Only confirmed gaps may feed Screenplay language admission. Adapter runner, probe and admission diagnostics are classified as `operations`.

### Entries

Optional members are omitted when they are absent. Collections are always present, even when empty. Enum values are strings in `JsonNamingPolicy.CamelCase` form (`CSharp` becomes `cSharp`) and never integers.

- **adapter** has these members:
  - `id` and `version` come from `AdapterDescriptor.Identity`.
  - `sourceLanguage` and `category` come from the descriptor.
  - `considered`, `probed` and `executed` are booleans.
  - `outcome` is the camelCase `AdapterRunDisposition`.
  - `disposition` is the report disposition.
  - `probeEvidence` is an array of `{apiCapability?, source?, subject?}`. `AdapterProbeEvidence.Description` is excluded.
- **rule** has `id` and `version` (from `GenerationDerivationRuleIdentity`), plus `inputs` and `outputs` as `FactId` arrays.
- **fact** has these members:
  - `id` is the `FactId`, unique within the report.
  - `subject` is the `SubjectId`.
  - `family` is the fact family name.
  - `origin` is `direct` or `derived`.
  - `purpose` and `disposition` are the report dimensions.
  - `producer` is `{adapter: {id, version}}` for a direct fact or `{rule: {id, version}}` for a derived fact.
  - `evidence` is `{adapter: {id, version}, strength, source?}`.
  - `inputs` is present for derived facts only. It holds the `GenerationFactLineage.Inputs`, which are resolved by `FactId`. `GenerationFactLineage.Evidence` is not copied, because it can be recovered from the inputs.
  - `realizationFiles` holds portable relative paths taken from `File` or `ImplementationFile`.
  - `meaning` is optional and holds the id of the meaning entry the fact is lowered into.
- **observation** has these members:
  - `id` is the lowercase hex SHA-256 of the observation's own canonical bytes without `id`.
  - `code` is a `GEN` code, or `admission.<camelCaseCode>` for an admission diagnostic.
  - `severity`, `outcome?`, `purpose`, `category` and `disposition` are as described above.
  - `facts` holds the direct links from `GenerationDiagnostic.Facts`.
  - `lineage?` is `{rule: {id, version}, inputs: [FactId]}`, the derived links from `GenerationDiagnostic.Lineage`.
  - `subject?` and `source?` give the location.
- **source range** has these members:
  - `document` is `authored`, or `generated` for compiler verification locations in the `.play` output.
  - `file` is `{project, path}`, present only for authored ranges that have a `SourceFileIdentity`.
  - `startLine`, `startColumn`, `endLine` and `endColumn` are 1-based integers.
  - `SourceRange.Path`, the display path, is never written.
- **meaning** has these members:
  - `id` is `<kind>:<Module>.<Feature...>.<Slice>.<Name>`.
  - `kind` is the declaration kind.
  - `definition` is an immutable value tree (`GenerationReportValue`).
  - The meaning is projected from the verified, lowered `ApplicationSyntax`. Every `FileReferenceSyntax` and syntax location is dropped, and unordered child collections are sorted. Meaning entries never contain a `SubjectId`, `FactId`, adapter, file or evidence.
  - The definition shape for each kind is fixed, together with the conformance vectors, in the implementation wave that builds the meaning projector.
  - Linking a fact to a meaning entry needs an internal addition to `ScreenplayLoweringCoverage` that records the declaration produced for each lowered key.

### Example

The example is a tiny model: one project, one adapter, one lowered event, one derived binding and one omitted relationship. It is pretty-printed for reading, but the canonical bytes are compact (see the next section). The hash values are illustrative.

```json
{
  "adapters": [
    { "category": "applicationFramework", "considered": true, "disposition": "reportOnly", "executed": true,
      "id": "cratis.arc", "outcome": "admitted", "probeEvidence": [], "probed": true,
      "sourceLanguage": "cSharp", "version": "19.2.0" }
  ],
  "facts": [
    { "disposition": "represented", "evidence": { "adapter": { "id": "cratis.arc", "version": "19.2.0" },
        "source": { "document": "authored", "endColumn": 2, "endLine": 9,
          "file": { "path": "AddItem/ItemAdded.cs", "project": "Shop.Catalog" },
          "startColumn": 1, "startLine": 6 }, "strength": "exact" },
      "family": "artifact", "id": "arc:Shop.Catalog:ItemAdded", "meaning": "event:Catalog.AddItem.ItemAdded",
      "origin": "direct", "producer": { "adapter": { "id": "cratis.arc", "version": "19.2.0" } },
      "purpose": "businessMeaning", "realizationFiles": ["AddItem/ItemAdded.cs"],
      "subject": "Shop.Catalog:Shop.Catalog.AddItem.ItemAdded" },
    { "disposition": "notRepresented", "evidence": { "adapter": { "id": "cratis.arc", "version": "19.2.0" },
        "strength": "conventional" },
      "family": "relationship", "id": "arc:Shop.Catalog:ItemAdded->Inventory", "origin": "direct",
      "producer": { "adapter": { "id": "cratis.arc", "version": "19.2.0" } },
      "purpose": "businessMeaning", "realizationFiles": [],
      "subject": "Shop.Catalog:Shop.Catalog.AddItem.ItemAdded" },
    { "disposition": "represented", "evidence": { "adapter": { "id": "cratis.arc", "version": "19.2.0" },
        "strength": "exact" },
      "family": "typeUseBinding", "id": "gen:type-use-binding:7", "inputs": ["arc:Shop.Catalog:ItemAdded.Name:type"],
      "meaning": "event:Catalog.AddItem.ItemAdded", "origin": "derived",
      "producer": { "rule": { "id": "cratis.screenplay.type-use-binding", "version": "1.0.0" } },
      "purpose": "businessMeaning", "realizationFiles": [],
      "subject": "Shop.Catalog:Shop.Catalog.AddItem.ItemAdded" }
  ],
  "fingerprints": {
    "generatedSource": { "algorithm": "play-utf8-sha256", "value": "c6a57d1ce07e8eeea79138233e35689843e654d815f5e4bead756e582b6662a7", "version": 1 },
    "realization": { "algorithm": "realization-jcs-sha256", "value": "26fb5bf48193c1a3bfedd105b7128e7782eb2b604679e90316f94bdc1b456056", "version": 1 },
    "semantic": { "algorithm": "meaning-jcs-sha256", "value": "958151c22588852ae533f1e67a3c78c75bcaeda5437597ceaf5976778c007772", "version": 1 }
  },
  "meaning": [
    { "definition": { "properties": [{ "name": "Name", "type": "String" }] },
      "id": "event:Catalog.AddItem.ItemAdded", "kind": "event" }
  ],
  "observations": [
    { "category": "uncertainty", "code": "GEN0039", "disposition": "notRepresented",
      "facts": ["arc:Shop.Catalog:ItemAdded->Inventory"],
      "id": "5394b106aebd022fd6a2f0add3fd301187d804b76e5cdb1972912ff9c6c1c857",
      "outcome": "unsupported", "purpose": "businessMeaning", "severity": "warning",
      "subject": "Shop.Catalog:Shop.Catalog.AddItem.ItemAdded" }
  ],
  "producer": { "generation": "0.18.0", "screenplay": "7.31.0" },
  "projects": [{ "id": "Shop.Catalog" }],
  "rules": [
    { "id": "cratis.screenplay.type-use-binding", "inputs": ["arc:Shop.Catalog:ItemAdded.Name:type"],
      "outputs": ["gen:type-use-binding:7"], "version": "1.0.0" }
  ],
  "schema": "cratis.screenplay.generation.report",
  "schemaVersion": "1.0"
}
```

To keep the example short, it omits the direct `artifactMemberTypeUse` input fact. A real report must contain that fact, because every `inputs` entry has to resolve to a fact in the roster.

## Canonical serialization

The canonical encoding is the JSON Canonicalization Scheme (RFC 8785), restricted further by the following rules:

- **Encoding.** The bytes are UTF-8 without a BOM. There is no insignificant whitespace and no trailing newline.
- **Member order.** Members are sorted by UTF-16 code unit, as RFC 8785 requires. Member order in documentation is presentation only.
- **Numbers.** Only integers appear: line and column numbers and fingerprint versions. There are no floating-point values, and versions that look like numbers (`schemaVersion`, package and rule versions) are strings.
- **Strings.** Strings must already be NFC, trimmed and free of control characters, which is the rule the internal `AdapterContributionText.IsNormalized` applies at admission. The writer refuses a string that breaks this rule. It never normalizes one. Strings are escaped as RFC 8785 specifies.
- **Absence.** An absent optional member is omitted, never written as `null`. Collections are written even when empty.

Every collection is sorted by its key with ordinal comparison. The entry's own canonical bytes are the final tie-breaker. Exact duplicates are collapsed. Two entries with the same identity but different content cause a refusal.

| Collection | Sort key | Duplicate key with different content |
| --- | --- | --- |
| `projects` | `id` | Not possible |
| `adapters` | `id`, then `version` | Tie-break by bytes (mirrors `CanonicalAdapters`) |
| `adapters[].probeEvidence` | `apiCapability`, `subject`, then `source` | Tie-break |
| `rules` | `id`, then `version` | Refuse |
| `rules[].inputs` and `outputs`, `facts[].inputs`, `observations[].facts`, `observations[].lineage.inputs` | `FactId` | Collapse |
| `facts` | `id` | Refuse (see open question 6) |
| `facts[].realizationFiles` | Path | Collapse |
| `meaning` | `id` | Refuse |
| `observations` | `id` | Collapse (identical canonical content) |

Two observations that differ only in their message have the same `id` and collapse to one. The prose is still available in `GenerationReportResult.Presentation`.

The canonical bytes exclude the following, which carry no identity: diagnostic messages, `Evidence.Explanation`, `AdapterProbeEvidence.Description`, exception text and stack traces, source excerpts, `SourceRange.Path`, absolute or host-specific paths, and the `.play` text itself (only its hash is included).

The writer refuses to emit a report when it finds any of the following:

- A `SourceFileIdentity.Path` or realization file that is not a portable relative path. This means a rooted path, a drive letter, a backslash, or an empty, `.` or `..` segment (including percent-encoded forms), which is the rule `AdapterContributionAdmissionValidator` applies to file identities.
- An identity string (`FactId`, `SubjectId`, project, adapter or rule id) that is not normalized, or that starts with `/`, `\\`, `~`, or a drive prefix such as `C:`.
- A lineage input or link that does not resolve to exactly one fact in the roster.
- A fact that would appear twice in the roster.
- A `GenerationFactDisposition.Unknown` value.
- A fact type that has no family or purpose mapping.

## Fingerprints

The fingerprints are versioned independently. Each one is `{algorithm, version, value}`, and `value` is 64 lowercase hex characters. Two fingerprints are comparable only when their `algorithm` and `version` are equal. A different version means the values cannot be compared, not that they differ.

| Fingerprint | Input bytes | Location |
| --- | --- | --- |
| `semantic` (`meaning-jcs-sha256`, v1) | SHA-256 of `cratis.screenplay.generation.meaning/1` + LF + canonical bytes of the `meaning` array | In the report |
| `realization` (`realization-jcs-sha256`, v1) | SHA-256 of `cratis.screenplay.generation.realization/1` + LF + canonical bytes of the object `{adapters, facts, observations, projects, rules}` | In the report |
| `generatedSource` (`play-utf8-sha256`, v1) | SHA-256 of the exact UTF-8 bytes of `GeneratedScreenplayDefinition.Source`, without normalization | In the report |
| `reportBytes` (`report-sha256`, v1) | SHA-256 of `CanonicalBytes` | Detached, in `GenerationReportResult.ReportBytes` |

The semantic and realization fingerprints exclude `producer`, `schema` and `schemaVersion`. A Generation release or an additive schema change therefore moves neither of them, unless the projected content changes. A minor schema version bump can move the report-byte fingerprint.

The semantic fingerprint must **not** move for any of these changes:

- Permuting adapters, projects, facts or diagnostics.
- Changing `File` or `ImplementationFile` values, or the `FileReferenceSyntax` in `.play` output (#50).
- Changing evidence ranges, strength or explanation, or adapter ids or versions.
- Changing `FactId` or `SubjectId` values, such as renaming a namespace or project, when the Screenplay declaration identity stays the same.
- Changing derivation rule versions without a change in output.
- Adding or removing facts with purpose `realization` or `uncertain`, or facts with disposition `reportOnly`.
- Changing diagnostic prose, or upgrading the Generation package.

The semantic fingerprint moves when a represented declaration changes, or when a fact enters or leaves `represented`. Equal semantic fingerprints do not mean that two runs are equally complete. Losses and dispositions remain visible in the realization section.

Screenplay 7.31.0 exposes no model-level semantic revision that this design could rely on. If Screenplay publishes one, it is added as a fourth fingerprint (`screenplaySemanticRevision`) in a minor schema version, and the Generation-owned `semantic` fingerprint stays unchanged.

## Versioning and compatibility

The recommended policy has these parts:

- **Schema identity.** Readers check `schema` first. `schemaVersion` has the form `"<major>.<minor>"`.
- **Minor (additive) changes.** These include a new optional member, a new collection, a new enum value, a new fingerprint kind, or a new entry in the classification table for a code that was not classified before. Any change that alters canonical bytes for the same input needs at least a minor bump.
- **Major (breaking) changes.** These include removing or renaming a member, changing a member's type or meaning, making an optional member required, removing an enum value, reclassifying an existing value, changing a sort key, the encoding, or how an identity or `id` is derived, and changing which entries a section contains.
- **Readers.** A reader rejects an unknown `schema` or an unknown major version. It accepts a higher minor version, ignores unknown members, and keeps unknown members when it re-emits an envelope (the CLI keeps unknown fragments). Every enum is open on read: an unknown value is kept as an opaque string and treated as `uncertain` or `unresolved` for decisions, never as `represented` or as a confirmed `eventModelGap`.
- **Writers.** A Generation release writes exactly one schema version. It never emits `unknown` for a dimension. It refuses instead.
- **Deprecation.** A deprecated member is still written, and documented as deprecated, until the next major version. Removing it is a major change.
- **Fingerprints.** Changing the input or algorithm of one fingerprint bumps only that fingerprint's `version`. It does not affect the schema version, unless the shape of the fingerprint object changes.
- **Package SemVer.** A schema major version ships only in a breaking package release, labelled `breaking-change` while the package is at 0.x. A schema minor version ships in a package minor release. A patch release must not change canonical bytes for the same input, except to fix a documented defect that the release notes call out.
- **Published contract.** This page, the JSON Schema file (**proposed**) and pinned conformance vectors (**proposed**) together form the contract. CI runs the vectors and fails when none load.

Rejected alternatives:

- An integer version bumped on every change. This forces every reader to update for additive changes.
- No schema version, relying on the package version. This couples the report to unrelated releases and fails outside .NET.
- A `$schema` URI as the version. It needs hosted schemas, and it can still be added later as an additive member.
- A schema-declared member order instead of RFC 8785. This needs a custom writer for each type, and external parties cannot verify it with standard tools.
- Writing several schema versions from one release. This multiplies the test surface for no current consumer.
- Closed enums that fail on unknown values. Every added value would then become a breaking change.

## Test plan for the implementation increment

Specs go under `Source/DotNET/Generation.Specs/for_GenerationReport/` (**proposed**), in the existing `for_`/`when_`/`should_` style.

| Spec | Facts |
| --- | --- |
| `when_permuting_inputs` | `should_produce_identical_canonical_bytes` and `should_produce_identical_fingerprints`, with adapters, contribution facts, projects and diagnostics permuted (parameterized) |
| `when_changing_only_realization` | `should_keep_the_semantic_fingerprint` and `should_change_the_realization_fingerprint`. The parameterized changes are a file value, an evidence range, an adapter version, `FactId` and `SubjectId` renames, an added realization-only fact, and a changed message |
| `when_changing_represented_meaning` | `should_change_the_semantic_fingerprint` |
| `when_projecting_lineage` | `should_list_each_final_direct_and_derived_fact_once`, `should_resolve_every_input_by_fact_id` and `should_link_observations_directly_and_through_lineage` |
| `when_identities_are_unsafe` | `should_refuse_emission`, `should_return_no_bytes` and `should_return_the_unchanged_definition`. The parameterized cases are a rooted or drive or `..` realization file, a non-NFC subject, control characters, a duplicate `FactId` across adapters, and a dangling input |
| `when_excluding_prose` | `should_not_contain_messages_explanations_or_probe_descriptions` (sentinel strings in every prose field) |
| `when_generating_a_report` | `should_return_the_same_definition_as_generate` |
| `when_classifying_facts` | `should_classify_every_fact_family` and `should_map_every_known_disposition` (reflection over `GenerationFact` subtypes) |
| `when_reading_conformance_vectors` | `should_reproduce_pinned_bytes_and_fingerprints` and `should_load_at_least_one_vector` |
| `when_writing_canonical_json` | `should_round_trip_through_an_rfc8785_canonicalizer` |

The gate is to build and run the specs for `Generation` and `Generation.Specs`, plus `dotnet pack` with package validation against `0.16.0`.

The work should be delivered in this order:

1. Contracts and classification.
2. The one-pass refactor, covered by the `Generate` regression specs.
3. The meaning and realization projectors.
4. The writer, fingerprints and vectors.
5. The JSON Schema and docs.

## Open questions for the owner

1. **Meaning source.** Should meaning be projected from the verified `ApplicationSyntax` with file references removed (recommended), or from resolved graph semantics, which are keyed by `SubjectId`?
2. **Versioning.** Do you accept the `"major.minor"` `schemaVersion` and the policy above?
3. **Encoding.** Do you accept RFC 8785 as the canonical encoding?
4. **Partial lowering.** Should `PartiallyLowered` map to `represented` plus an explicit loss observation (recommended), or to `notRepresented`?
5. **Classification tables.** Do you approve the purpose-by-family table, and which `GEN` codes count as `eventModelGap`? Until you decide, the classification table has no `eventModelGap` entries.
6. **Duplicate identities and unlocated ranges.** Admission rejects duplicate `FactId` values within one contribution (`DuplicateFactId`). I did not find a check across adapters on `main`. Should the report refuse such duplicates (recommended), or key facts by producer and id? Separately, should an authored range without a `SourceFileIdentity` omit `file` (recommended) or be refused?
7. **Meaning definition type.** Should `definition` be a generic immutable value tree (recommended for v1), or typed records for each declaration kind?
8. **Producer versions.** Should the `producer` versions stay inside the canonical bytes (recommended), or move to the CLI envelope?
9. **Reader.** Should v1 ship a public observational reader, or only the writer, the JSON Schema and vectors (recommended)?
10. **Contract location.** Should the JSON Schema and vectors live in this repository (recommended) or in a shared contracts location? Also, what fragment name should the CLI envelope register?
