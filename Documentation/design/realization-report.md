---
title: Realization and provenance report (design proposal)
description: Proposed wire schema, canonical serialization, fingerprints and compatibility policy for the deterministic realization report tracked in Screenplay.Generation#24.
---

The realization and provenance report (slice 1), represented meaning and its fingerprint (slice 2a), and fact-to-meaning links with their disposition invariant (slice 2b) are implemented. Diagnostic messages are returned beside the report (slice 3a). The JSON Schema and conformance vectors cover the current preview, `0.3`. Version `1.0` waits until the CLI has rendered and stored a real report and the [remaining shape decisions](#before-10) are settled.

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
    public required GenerationReportProducer Producer { get; init; }        // Detached package versions; never part of CanonicalBytes.
    public ImmutableArray<GenerationDiagnostic> Refusals { get; init; } = [];
    public ImmutableArray<GenerationReportMessage> Presentation { get; init; } = []; // Non-canonical prose keyed by observation id.
}

public static class GenerationReportWriter
{
    public static ImmutableArray<byte> Write(GenerationReport report);
}
```

The report DTOs (**proposed**) are `GenerationReport`, `GenerationReportProducer`, `GenerationReportFingerprints`, `GenerationReportFingerprint`, `GenerationReportProject`, `GenerationReportAdapter`, `GenerationReportProbeEvidence`, `GenerationReportRule`, `GenerationReportMeaning`, `GenerationReportFact`, `GenerationReportEvidence`, `GenerationReportSourceRange`, `GenerationReportFile`, `GenerationReportObservation`, `GenerationReportMessage`, `GenerationReportLineage` and `GenerationReportValue`. The enums are `GenerationReportPurpose`, `GenerationReportDisposition`, `GenerationReportCategory`, `GenerationReportFactOrigin` and `GenerationReportDocument`.

Design rules:

- **One pass.** Extract the body of the snapshot `Generate` into an internal run (graph, derivation, lowering result and coverage, printed source, verification diagnostics, final fact records, runner diagnostics). `Generate` returns the definition from that run. `GenerateReport` returns the same definition plus an internal projector's output. The pass is never re-run for the report.
- **Deeply immutable.** Use sealed records, `ImmutableArray<T>`, strings, integers and enums only. There is no `IReadOnlyList<T>` (`ResolvedApplicationGraph` uses it, but the report does not). Record `Equals` is not the equality contract, because `ImmutableArray` compares by reference. Two reports are equal when their `CanonicalBytes` are equal.
- **No reuse of Contracts records in the wire model.** `SourceRange.Path` is a host display path and `Evidence.Explanation` is prose, so the report defines its own `GenerationReportSourceRange` and `GenerationReportEvidence` that carry only canonical fields.
- **Generation, not Generation.Contracts.** Adapters do not construct reports. Keeping these types out of the adapter-facing Contracts package means that adapter packages do not take on a new compatibility surface. The report also needs the lowerer and the Screenplay compiler, and only Generation references `Cratis.Screenplay`.
- **Additive only.** Package validation compares against `0.16.0` (`Directory.Build.props`). A new method on a sealed class and new types are additive, so no `CompatibilitySuppressions.xml` entries are expected.
- **Refusal, not redaction.** Unsafe identities (see the serialization section) produce `Refusals` (new `GEN` codes, **proposed**, taking the next free numbers in `GenerationDiagnosticCodes`), a null `Report` and empty bytes. `Definition` is still returned unchanged, so refusing a report never changes `.play` output or `Definition.Diagnostics`.

## Report schema

The document has the following top-level members. They are listed here in canonical (sorted) order.

Package versions are not in the document. The `generation` and `screenplay` package versions (without `+build` metadata) are returned separately as `GenerationReportResult.Producer`, and the CLI envelope records them. Keeping them out makes "same input, same bytes" hold across patch releases.

| Member | Type | Content |
| --- | --- | --- |
| `adapters` | array of adapter | Every `AdapterRunRecord`, whether considered, probed, executed or not |
| `facts` | array of fact | The normative roster: the final direct records plus derived records, each exactly once |
| `fingerprints` | object | `generatedSource` and `realization`, each a fingerprint object, plus `semantic` when meaning is present |
| `meaning` | optional array of meaning | Represented portable business semantics from verified syntax only |
| `observations` | array of observation | Diagnostics projected without prose |
| `omissions` | optional array of omission | Verified syntax that `meaning` does not carry; present exactly when `meaning` is |
| `projects` | array of project | The distinct `SourceFileIdentity.Project` values that the report references |
| `rules` | array of rule | Every `GenerationDerivationRuleRecord` |
| `schema` | string | The constant `cratis.screenplay.generation.report` |
| `schemaVersion` | string | `"0.4"`, in `major.minor` form |

### Dimensions

Purpose, disposition and category are separate fields. None of them is computed from another, and the fact origin (`direct` or `derived`) is independent of all three.

- **purpose** (`businessMeaning`, `realization`, `operations`, `uncertain`) says what the entry is about.
- **disposition** (`represented`, `reportOnly`, `notRepresented`, `unresolved`, `rejected`) says what happened to the entry.
- **category** (`eventModelGap`, `realization`, `operations`, `uncertainty`) applies to observations only and says what kind of finding the observation is.

The fact purpose comes from the fact family. A proposed internal table is complete over the `GenerationFact` subtypes, and a reflection spec enforces that completeness:

| Purpose | Families (wire names are camelCase `GenerationFactCapability` members) |
| --- | --- |
| `businessMeaning` | `artifact`, `artifactPlacement`, `relationship`, `productionMapping`, `conceptRepresentation`, `conceptAttribute`, `conceptValidationRule`, `specificationScenario`, `specificationStep`, `specificationValue`, `backendScope`, `artifactDeclaration`, `artifactMemberDeclaration`, `typeUseBinding`, and `artifactMemberRole` when the role is `EventSourceIdentifier` (the same rule as the private `ContributesSyntax` in `GenerationFactDispositionCalculator.cs`) |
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

Optional members are omitted when they are absent. Collections are always present, even when empty, except `meaning` and `omissions`. Enum values are strings in `JsonNamingPolicy.CamelCase` form (`CSharp` becomes `cSharp`) and never integers.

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
  - `inputs` is present for derived facts only. It holds the `GenerationFactLineage.Inputs`, which are resolved by `FactId`.
  - `lineageEvidence` is present for derived facts only. It holds every `GenerationFactLineage.Evidence` item, projected like `evidence`. It is copied, not recomputed from the inputs, because lineage evidence can include evidence that no input fact carries as its own `Evidence`. For example, `MixedSlicePlacementNormalization` adds `ArtifactPlacementFact.MixedSliceFallback.Evidence`.
  - `realizationFiles` holds portable relative paths taken from `File` or `ImplementationFile`.
  - `meaning` is optional and holds the id of the meaning entry the fact is lowered into. Only a `represented` fact in a verified run has it. It is absent for every other disposition, when the meaning is omitted, and for an imperative production, which is represented by the handler and has no meaning entry (decision 11). A type binding or member role is also `represented` without a link when the lowered declaration does not print its member, or the fact's effect: a type binding links only when the printed type is the bound concept or composite rather than the observed name, a reducer prints no members, and a query marks only its `by` key as identifying. The writer refuses a link that targets no meaning entry (`GEN0107`) or sits on a fact that is not `represented` (`GEN0108`). Projection also refuses a fact that resolves to two entries (`GEN0106`).
- **observation** has these members:
  - `id` is the lowercase hex SHA-256 of the observation's own canonical bytes without `id`. Because those bytes include `producer`, failures from different producers keep different ids.
  - `producer` records where the diagnostic was raised. It is one of the following:
    - `{adapter: {id, version}, stage}`, where `stage` is `probe`, `execution`, `contribution` or `admission`.
    - `{rule: {id, version}}` for a derivation rule.
    - `{stage}`, where `stage` is `host`, `resolution`, `lowering`, `verification` or `disposition`.
  - The projector reads `producer` from each diagnostic's originating collection, before any `CanonicalDiagnostics` merge. For a matching diagnostic within one adapter record, it checks `AdapterProbeBlocked.Diagnostics` (`probe`), then `AdapterExecutionCompleted.Contribution.Diagnostics` (`contribution`), then `AdapterRunRecord.Execution.Diagnostics` (`execution`). The runner copies contribution diagnostics into execution diagnostics on completion, so an execution copy keeps its `contribution` producer and is listed once. Attribution to the record also matters because `DotNetAdapterDiagnostics.Error` names the adapter only in its message, which the canonical bytes exclude.
  - `AdapterRunSnapshot.Diagnostics` is an aggregate, not a host-only array. `DotNetAdapterRunner` copies every probe and execution diagnostic into it (`DiagnosticsFrom`) next to its project and host diagnostics, and the snapshot contract does not record where each entry came from. The projector does not change the runner or the contract. It reconciles the aggregate against the per-record collections instead:
    - The match key is the full diagnostic key `Canonical.Diagnostic`, which covers severity, code, display path, range, subject and message.
    - A snapshot entry whose key equals the key of some record's probe, contribution or execution diagnostic is a copy. It is dropped, and the record-level entry or entries carry the producer.
    - Every other snapshot entry gets `producer {stage: host}`.
    - Matching includes the message, which names the adapter, so copies are attributed exactly. A host diagnostic that is textually identical to an adapter diagnostic would be absorbed into it. This is accepted and recorded.
  - The pipeline passes some diagnostics through unchanged, such as contribution diagnostics fed to the resolver, or runner diagnostics added again by `ScreenplayDefinitionGenerator.RunnerDiagnostics`. These are reconciled the same way against their originating collection, so each one keeps its original producer and is listed once.
  - `code` is a `GEN` code, or `admission.<camelCaseCode>` for an admission diagnostic.
  - `severity`, `outcome?`, `purpose`, `category` and `disposition` are as described above.
  - `facts` holds the direct links from `GenerationDiagnostic.Facts`.
  - `lineage?` is `{rule: {id, version}, inputs: [FactId], evidence: [evidence]}`. It holds the derived links and the typed lineage evidence from `GenerationDiagnostic.Lineage`.
  - `subject?` and `source?` give the location.
- **source range** has these members:
  - `document` is `authored`, or `generated` for compiler verification locations in the `.play` output.
  - `file` is `{project, path}`, present only for authored ranges that have a `SourceFileIdentity`.
  - `startLine`, `startColumn`, `endLine` and `endColumn` are 1-based integers.
  - `SourceRange.Path`, the display path, is never written.
- **meaning** has these members:
  - `kind` is one of `concept`, `type` (composite type), `command`, `event`, `query`, `readModel`, `reducer` or `specification`. These are the kinds Generation lowers today (`LoweringSupport.CanLower`, `ConceptLowering`, `SpecificationSyntaxLowerer`).
  - Slice-owned kinds have a required `sliceKind` member (`stateChange`, `stateView`, `automation` or `translate`, from `SliceSyntax.Type`). `SliceLowering.BuildModule` emits the slice kind separately from the slice name, and the id contains only the name. A change to the kind alone therefore still changes the meaning.
  - `id` is `<kind>:<scope>.<Name>`. For slice-owned kinds, `<scope>` is `<Module>.<Feature>[.<Feature>...].<Slice>`. Concepts and composite types are application-level: `concept:<Name>` and `type:<Name>` have no scope.
  - Every segment must be NFC-normalized and match the Screenplay identifier pattern for its kind: `\w+` for the concept name and `[A-Za-z_]\w*` for all other segments. Otherwise emission is refused.
  - Declarations of one kind can share a name in a slice. When their canonical content is identical, they are one entry with the plain id. When it differs, each distinct entry has the id `<kind>:<scope>.<Name>~<digest>`, where `<digest>` is the lowercase hex SHA-256 (64 characters) of the entry's canonical bytes without `id`. The digest never uses a subject, fact id, file or position, and `~` cannot occur in an identifier. Treat ids as opaque. A writer input with two entries that have the same final id is refused.
  - `definition` is an immutable value tree (`GenerationReportValue`).
  - The meaning is projected from the verified, lowered `ApplicationSyntax`. Descriptions are authoring prose, not meaning. The domain name is also excluded: it comes from the caller's `ScreenplayGenerationOptions.Domain`, not from facts, and meaning ids start at the module. Renaming the domain changes `generatedSource`, not `semantic`.
  - Every `FileReferenceSyntax` and syntax location is dropped. Wrappers that exist only because of a file are dropped too:
    - The query `PerformerSyntax`, which `ArtifactLowering.BuildQuery` creates only when `ArtifactDefinition.File` is set.
    - The command `HandlerSyntax`, which `ArtifactLowering.BuildCommand` creates only when there is a file, and only when there are no declarative produces or there is imperative production.
    - The file on each `ReducerRuleSyntax`. The rule itself is kept.
  - Whether a declaration is realized by a file is a realization fact, not meaning. Imperative production that is lowered only through the handler therefore shows up as facts with disposition `represented` and no meaning link. Decision 11 keeps it out of meaning rather than adding a file-free `imperative: true` flag. Meaning entries never contain a `SubjectId`, `FactId`, adapter, file or evidence.
  - Every array inside `definition` is declared either ordered or set-like (see the next section). The writer refuses an array that the schema does not classify. The field list is below.
  - A verified report includes `meaning` (possibly empty) and `fingerprints.semantic`. If the generated document does not compile or its round trip is unstable, both members are omitted; the report still includes the verification observations. A verification warning alone does not omit either member.
  - Facts link to entries through their `meaning` member. A partially lowered fact must also be listed by an observation with outcome `unsupported`; otherwise projection refuses it (`GEN0107`, `facts.disposition`).

| Kind | `definition` members |
| --- | --- |
| `concept` | `type`, enum-only `values` (`{name, number?}`), `attributes` (`{name, reason?}`), `validations` |
| `type`, `event`, `readModel` | `properties` |
| `command` | `properties`, `validations`, `produces` (`{event}`), `reads` (`{readModel, sourceMember?}`) |
| `query` | `returns` (type use), optional `by` (parameter), `parameters` |
| `reducer` | `readModel`, `rules` (`{event}`) |
| `specification` | `steps` |

A type use has `type` and, when true, `collection` and `optional`. A property or parameter adds `name`; a property also includes `identifier` when true. The report uses this same flag for each read-model property with an explicit Screenplay `key` modifier. It does not add a separate `key` member or mark keys inferred from queries. Validations are `{property, predicate, message?}`. Event and read model references retain their syntax names, not guessed ids.

Specification steps have `phase` and `kind` (`event`, `readModel`, `command`, `query` or `error`), with `artifact`, `eventSource`, `values`, `arguments`, `results` or `error` as applicable. `values` and `arguments` contain `{name, value}` mappings; each result is `{values}`. An event source or mapped value is a literal `{kind, value?}`. The literal kinds are `text`, `number`, `boolean` and `null`; `null` omits `value`. Number values are invariant-culture strings, so encoding the projected value does not introduce additional numeric rounding.

Names, type names and slice kinds must be normalized. Attribute reasons, validation predicates and messages, expected errors, and text literals are authored content. They may be empty, untrimmed or multi-line; the writer escapes them without normalization. Lone surrogates are refused in all text.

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
      "lineageEvidence": [{ "adapter": { "id": "cratis.arc", "version": "19.2.0" }, "strength": "exact" }],
      "meaning": "event:Catalog.AddItem.ItemAdded", "origin": "derived",
      "producer": { "rule": { "id": "cratis.screenplay.type-use-binding", "version": "1.0.0" } },
      "purpose": "businessMeaning", "realizationFiles": [],
      "subject": "Shop.Catalog:Shop.Catalog.AddItem.ItemAdded" }
  ],
  "fingerprints": {
    "generatedSource": { "algorithm": "play-utf8-sha256", "value": "c6a57d1ce07e8eeea79138233e35689843e654d815f5e4bead756e582b6662a7", "version": 1 },
    "realization": { "algorithm": "realization-jcs-sha256", "value": "26fb5bf48193c1a3bfedd105b7128e7782eb2b604679e90316f94bdc1b456056", "version": 2 },
    "semantic": { "algorithm": "meaning-jcs-sha256", "value": "958151c22588852ae533f1e67a3c78c75bcaeda5437597ceaf5976778c007772", "version": 1 }
  },
  "meaning": [
    { "definition": { "properties": [{ "name": "Name", "type": "String" }] },
      "id": "event:Catalog.AddItem.ItemAdded", "kind": "event", "sliceKind": "stateChange" }
  ],
  "observations": [
    { "category": "uncertainty", "code": "GEN0039", "disposition": "notRepresented",
      "facts": ["arc:Shop.Catalog:ItemAdded->Inventory"],
      "id": "5394b106aebd022fd6a2f0add3fd301187d804b76e5cdb1972912ff9c6c1c857",
      "outcome": "unsupported", "producer": { "stage": "lowering" }, "purpose": "businessMeaning", "severity": "warning",
      "subject": "Shop.Catalog:Shop.Catalog.AddItem.ItemAdded" }
  ],
  "projects": [{ "id": "Shop.Catalog" }],
  "rules": [
    { "id": "cratis.screenplay.type-use-binding", "inputs": ["arc:Shop.Catalog:ItemAdded.Name:type"],
      "outputs": ["gen:type-use-binding:7"], "version": "1.0.0" }
  ],
  "schema": "cratis.screenplay.generation.report",
  "schemaVersion": "0.3"
}
```

To keep the example short, it omits the direct `artifactMemberTypeUse` input fact. A real report must contain that fact, because every `inputs` entry has to resolve to a fact in the roster.

### Omissions

Every member of the verified syntax is in one of three classes:

- **Represented.** `meaning`, or a declaration's id, carries it.
- **Omitted.** `meaning` does not carry it, so its presence adds an entry to `omissions`. A handler or performer with inline code is omitted. A validation rule or expression in a form that `meaning` cannot carry is omitted too.
- **Excluded.** The contract deliberately leaves it out, and it never adds an entry. This list is closed:
  - prose: `Description`, `Documentation`, `DescriptionLocation` and `DescriptionRawLength`;
  - the domain: `Domain`;
  - locations and formatting: `Location`, `SourceComments`, `DirectiveLocations`, `ParsedAutoMapMode`, `TargetLocation`, `SourceLocation`, `SourceLength`, `RawLocation`, `RawLength` and `NameWasEscaped`;
  - source options and parser bookkeeping: `SourceOptions`, `RetiredForms`, `IsPlacement`, `InlineProperty` and `HasGenerationMarker`;
  - file references: `File`;
  - file-only wrappers: a `Handler` or `Performer` that states nothing but a file;
  - members computed from other members: `IsEnum`, `AttributeNames` and `EffectiveDirection`.

An omission entry is `{declaration, id, kind, part?}`:

- `declaration` is the final meaning id, including any `~<digest>` suffix. A declaration without a meaning entry has `<kind>:<scope>.<Name>`, and application-level syntax uses `application`.
- Names in the id of an omission without a meaning entry are written in NFC, and control characters, lone surrogates, U+FFFE and trailing whitespace are written as `\uXXXX`, so no name can refuse a report.
- `kind` is the wire name of the declaration's kind.
- `part` is a fixed member name from the coverage table, such as `authorize` or `produces.mappings`, without an index. It is absent when the whole declaration is omitted.
- `id` is `declaration`, followed by `#<part>` when there is a part.

Entries are unique by `id`. Declarations that share one meaning entry share the union of their omissions. Text that is present but empty counts as stated. An omission records presence, not content, and never has a disposition or a link to a fact. In a [report for a printed document](#reports-for-printed-documents) a fact can link to an omission.

### Reports for printed documents

`PrintedDocumentReporter` reports on a `.play` document that another generator printed. The caller passes the document, the adapter, its admitted facts, its diagnostics and links from facts to declarations. The report has its own .NET type, `PrintedDocumentReport`, and schema `0.5`. It differs from `0.4` in these ways:

- `linkBasis` is required and always `callerStated`: the caller vouches for the links. The reporter only checks that each target exists exactly once.
- `fingerprints.generatedSource` is absent when the generator printed no document. Empty text is a document.
- A fact can have `omission` instead of `meaning`, when the declaration that represents it is omitted as a whole. A `0.4` report never has it, and the writer refuses it there.
- `rules` is always empty, and every fact is direct, because no derivation rule runs.
- The one adapter is `admitted` and executed, but not probed. That it is admitted is the caller's statement.

**Verification.** The document is verified when it compiles and the canonical printer prints back the same text. Otherwise the report has no `meaning`, `omissions` or `semantic` fingerprint. When there is a document, an observation from stage `verification` gives the reason. When there is none, only the absent `generatedSource` shows it.

**Links.** A link names the kind, the containers and the name of a declaration. The match is exact. A target that is missing, or that several declarations match, refuses the report, even when those declarations share one meaning entry. So does an omitted declaration whose omission `id` another declaration shares, because ids are normalized and names are not. Without a verified document the links are not resolved.

**Dispositions.** The first row that applies decides:

| Fact | Disposition |
| --- | --- |
| Linked, verified document | `represented`, also when a diagnostic names a loss |
| Linked, no verified document | `unresolved` |
| Named by a diagnostic with outcome `unsupported` | `notRepresented` |
| Named by a diagnostic with outcome `conflict` or `unknown` | `unresolved` |
| Listed as provenance only | `reportOnly` |
| None of these | `unresolved`, and the reporter adds observation `GEN0112` |

`GEN0112` names one fact that the input does not explain, whether or not the document is verified. The report is not refused, because the reader of the report often cannot fix the generator, and a refusal would tempt callers to list the fact as provenance only, which is false. A diagnostic without an outcome does not explain a fact.

**Unknown syntax.** The host may load a newer Screenplay compiler than this package was built with. The reporter compares the compiler's own typed JSON with the coverage table, and lists every member and node kind the table lacks as omitted. This has limits:

- The typed JSON leaves out locations, formatting and computed members, so new ones are not found.
- An unknown flag is listed also when it is false, because its default is unknown. A null or empty unknown member is not listed.
- A new value of a known enum or text member is not found.
- Members below an omitted member are not listed, because the omission already covers them.
- When the typed JSON refuses the tree, for example because it is nested too deeply, or has another shape than the tree, nothing is compared. The report then has the single entry `application#uncheckedSyntax`. The omissions of known syntax are still listed.

`GenerateReport` does not make this comparison, so its bytes do not change.

## Canonical serialization

The canonical encoding is the JSON Canonicalization Scheme (RFC 8785), restricted further by the following rules:

- **Encoding.** The bytes are UTF-8 without a BOM. There is no insignificant whitespace and no trailing newline.
- **Member order.** Members are sorted by UTF-16 code unit, as RFC 8785 requires. Member order in documentation is presentation only.
- **Numbers.** Only integers appear: line and column numbers and fingerprint versions. There are no floating-point values, and versions that look like numbers (`schemaVersion`, package and rule versions) are strings.
- **Strings.** Strings must already be NFC, trimmed and free of control characters, which is the rule the internal `AdapterContributionText.IsNormalized` applies at admission. The writer refuses a string that breaks this rule. It never normalizes one. Strings are escaped as RFC 8785 specifies.
- **Absence.** An absent optional member is omitted, never written as `null`. Collections are written even when empty.

RFC 8785 fixes member order and value encoding. It does not reorder arrays, so this schema defines the order of every array. Each array is one of two types:

- **Ordered.** Authored order is meaningful, so the order produced by resolution and lowering is kept, and duplicates are kept as well.
- **Set-like.** Order is not meaningful, so entries are sorted by a stated total key with ordinal comparison. The entry's own canonical bytes are the final tie-breaker. Exact duplicates are collapsed. Two entries with the same identity but different content cause a refusal, unless the table says otherwise.

The writer refuses any array this table does not classify. Changing a classification or a key is a breaking change.

| Collection | Type and key | Same key, different content |
| --- | --- | --- |
| `projects` | Set: `id` | Not possible |
| `adapters` | Set: `id`, then `version` | Tie-break by bytes (mirrors `CanonicalAdapters`) |
| `adapters[].probeEvidence` | Set: `apiCapability`, `subject`, then `source` | Tie-break |
| `rules` | Set: `id`, then `version` | Refuse |
| `rules[].inputs`, `rules[].outputs`, `facts[].inputs`, `observations[].facts`, `observations[].lineage.inputs` | Set: `FactId` | Collapse |
| `facts[].lineageEvidence`, `observations[].lineage.evidence` | Set: the evidence entry's canonical bytes | Collapse |
| `facts` | Set: `id` | Refuse (see decision 6) |
| `facts[].realizationFiles` | Set: path | Collapse |
| `meaning` | Set: `id` | Refuse. Projection collapses or suffixes colliding declarations first (decision 12) |
| `observations` | Set: `id` | Collapse (identical canonical content, including `producer`) |
| `omissions` | Set: `id` | Refuse. Projection lists each id once |
| `meaning[].definition.properties`, and query `parameters` | Ordered: authored member order. `Canonical.Artifact` keeps `ArtifactDefinition.Properties` in order. | Kept |
| `meaning[].definition.produces` (command) | Set: event name (`ArtifactLowering.BuildCommand` sorts them) | Collapse |
| `meaning[].definition.reads` (command) | Set: `readModel` name, then `sourceMember` (absent sorts first). `LoweringContext.RelationshipsFrom` orders them by relationship key, not by authored order. | Collapse |
| `meaning[].definition.rules` (reducer) | Set: event name (`ArtifactLowering.BuildReducer` sorts and de-duplicates them) | Collapse |
| `meaning[].definition.values` (enum concept) | Ordered: declaration order (`ConceptRepresentationDefinition.EnumerationValues`). Each entry is `{name, number?}`, so `EnumerationNumbers` is paired with its value by index rather than kept as a parallel array. | Refuse a duplicate name |
| `meaning[].definition.attributes` (concept) | Set: attribute name (`ConceptLowering` sorts them) | Refuse |
| `meaning[].definition.validations` (concept and command) | Set: `property`, `predicate`, then `message` (absent first) | Tie-break by bytes |
| `meaning[].definition.steps` (specification) | Ordered: given events, given read models, when, then events, then read models, then queries, then errors; list order within each group | Kept |
| Step `values`, `arguments`, `results`, and result `values` | Ordered: retain syntax order | Kept |

Two observations from the same producer that differ only in their message have the same `id` and collapse to one. `GenerationReportResult.Presentation` pairs every reported observation id with its distinct diagnostic messages, including admission messages. Entries are sorted by `ObservationId` and then `Message`, both using ordinal comparison. Messages are returned verbatim as non-canonical display text and may include host-specific paths. If emission is refused, `Presentation` is empty; the definition's diagnostics are unchanged.

The canonical bytes exclude the following, which carry no identity: diagnostic messages, `Evidence.Explanation`, `AdapterProbeEvidence.Description`, exception text and stack traces, source excerpts, `SourceRange.Path`, absolute or host-specific paths, and the `.play` text itself (only its hash is included).

The writer refuses to emit a report when it finds any of the following:

- A `SourceFileIdentity.Path` or realization file that is not a portable relative path. This means a rooted path, a drive letter, a backslash, or an empty, `.` or `..` segment (including percent-encoded forms), which is the rule `AdapterContributionAdmissionValidator` applies to file identities.
- An identity string (`FactId`, `SubjectId`, project, adapter or rule id) that is not normalized, or that starts with `/`, `\\`, `~`, or a drive prefix such as `C:`.
- A lineage input or link that does not resolve to exactly one fact in the roster.
- A fact that would appear twice in the roster.
- A `GenerationFactDisposition.Unknown` value.
- A fact type that has no family or purpose mapping.
- Omissions without a semantic fingerprint, two omissions with the same `id`, or an omission with an unsafe `declaration`, `kind` or `part`.

## Fingerprints

The fingerprints are versioned independently. Each one is `{algorithm, version, value}`, and `value` is 64 lowercase hex characters. Two fingerprints are comparable only when their `algorithm` and `version` are equal. A different version means the values cannot be compared, not that they differ.

| Fingerprint | Input bytes | Location |
| --- | --- | --- |
| `semantic` (`meaning-jcs-sha256`, v1) | SHA-256 of `cratis.screenplay.generation.meaning/1` + LF + canonical bytes of the `meaning` array | In the report |
| `realization` (`realization-jcs-sha256`, v2) | SHA-256 of `cratis.screenplay.generation.realization/2` + LF + canonical bytes of the object `{adapters, facts, observations, projects, rules}` | In the report |
| `generatedSource` (`play-utf8-sha256`, v1) | SHA-256 of the exact UTF-8 bytes of `GeneratedScreenplayDefinition.Source`, without normalization | In the report |
| `reportBytes` (`report-sha256`, v1) | SHA-256 of `CanonicalBytes` | Detached, in `GenerationReportResult.ReportBytes` |

No fingerprint inside the report covers `omissions`; only `reportBytes` does. Equal `semantic` values therefore cover `meaning` only. A reader compares `omissions` too, and if either list is non-empty, only an equal `generatedSource` shows that the omitted parts are the same.

The semantic and realization fingerprints exclude `schema` and `schemaVersion`, and package versions are not in the document at all. Fact and observation `producer` members are part of the realization fingerprint. A Generation release or an additive schema change therefore moves neither fingerprint, unless the projected content changes. A minor schema version bump can move the report-byte fingerprint.

The semantic fingerprint is a function of the represented meaning only. The guarantee is therefore conditional: the fingerprint does not move for any input change that leaves the represented meaning unchanged. It does **not** claim that technical inputs can never affect meaning. Derivation can turn a technical input into a meaning change. For example, `SourcePlacementCandidateDerivation` uses the evidence strength of `ArtifactSourcePlacementCandidateFact` (a realization fact) to choose the semantic slice kind, or to emit no placement at all. When that happens the represented meaning changes and the fingerprint moves, which is correct.

None of the following is an input to the semantic fingerprint. Each one moves it only through such a change in represented meaning:

- Permuting adapters, projects, facts or diagnostics. This must never move it, because the pipeline is order-independent.
- Changing `File` or `ImplementationFile` values, or the `FileReferenceSyntax` in `.play` output (#50).
- Changing evidence ranges, strength or explanation, or adapter ids or versions.
- Changing `FactId` or `SubjectId` values, such as renaming a namespace or project, when the Screenplay declaration identity stays the same.
- Changing derivation rule versions without a change in output.
- Adding or removing facts with purpose `realization` or `uncertain`, or facts with disposition `reportOnly`.
- Changing descriptions, diagnostic prose, or upgrading the Generation package.
- Renaming the caller-supplied domain (`ScreenplayGenerationOptions.Domain`). That changes `generatedSource`, not `semantic`.

The semantic fingerprint moves exactly when the `meaning` array changes: a represented declaration changes, appears or disappears. Removing one of several indistinguishable declarations does not move it, because they share one entry; the facts and `generatedSource` still show the removal. Equal semantic fingerprints do not mean that two runs are equally complete. Losses and dispositions remain visible in the realization section.

Screenplay 7.31.0 already exposes `ExecutableSemanticModel.Revision`, a deterministic revision over the canonical ESM content (`Semantics/ExecutableSemanticModel.cs`). The current verifier does not produce ESM. `compiler.Compile(source)` returns a `CompilationResult<ApplicationSyntax>` (`ScreenplayDefinitionGenerator.cs`, lines 139–143).

**v1 explicitly defers ESM binding.** The reasons are:

- `SemanticModelBinder.Bind` needs a `SemanticDocumentSet` with an authoritative `SemanticIdentityCatalog`, and Generation has no catalog for its in-memory document. Attachment contents are optional (`SemanticDocumentSet.Create(documents, identityCatalog)`), so attachments are not what blocks binding.
- The parameterless binder reads the current UTC year, so binding is deterministic only with an explicit assessment year.
- I have not verified that `Revision` is unaffected by changes that touch only file references or attachments. That is exactly the property the semantic fingerprint needs, and ESM carries implementation attachments.
- Binding would add a new failure mode to every `Generate` call.

If you approve binding later (decision 1), the shared pass binds the verified syntax once. The revision is then added as a fourth fingerprint, `esmRevision`, in a minor schema version, and the Generation-owned `semantic` fingerprint stays unchanged.

## Versioning and compatibility

The recommended policy has these parts:

- **Schema identity.** Readers check `schema` first. `schemaVersion` has the form `"<major>.<minor>"`. `Presentation` is outside the canonical bytes and does not affect `schemaVersion`.
- **Minor (additive) changes.** These include a new optional member, a new collection, a new enum value, a new fingerprint kind, or a new entry in the classification table for a code that was not classified before. Any change that alters canonical bytes for the same input needs at least a minor bump, except for the Screenplay package update described under Published contract.
- **Major (breaking) changes.** These include removing or renaming a member, changing a member's type or meaning, making an optional member required, removing an enum value, reclassifying an existing value, changing a sort key, the encoding, or how an identity or `id` is derived, and changing which entries a section contains. Wire enum values are camel-cased C# enum member names, so renaming an enum member is a breaking wire change.
- **Preview changes.** While the major version is 0, a minor version may break the shape. A reader of `0.x` accepts only the exact versions it knows. `0.3` adds the optional fact member `meaning`, which is an input to the realization fingerprint, so that fingerprint is `version` 2 (prefix `cratis.screenplay.generation.realization/2`). The semantic and generated-source fingerprints stay at `version` 1 with unchanged values. The content suffix on colliding meaning ids is additive, because every id that `0.2` could emit is unchanged. `0.4` adds the `omissions` collection. No fingerprint input, algorithm or version changes, but report bytes and their digests differ from `0.3` for the same input, and the `0.3` JSON Schema rejects a `0.4` report. A stored `0.3` report digest cannot be compared with a `0.4` one.
- **Readers.** A reader rejects an unknown `schema` or an unknown major version. For `1.x` and later it accepts a higher minor version of a known major, ignores unknown members, and keeps unknown members when it re-emits an envelope (the CLI keeps unknown fragments). Every enum is open on read: an unknown value is kept as an opaque string and treated as `uncertain` or `unresolved` for decisions, never as `represented` or as a confirmed `eventModelGap`.
- **Writers.** A Generation release writes exactly one schema version for each kind of report: `0.4` for a document it generated and `0.5` for a document another generator printed. The rule was one version for the whole release. It changed because a printed document needs members that a generated one never has, and giving both `0.5` would change the bytes of every existing report for nothing. A release never writes the same report in two versions. It never emits `unknown` for a dimension. It refuses instead.
- **Deprecation.** A deprecated member is still written, and documented as deprecated, until the next major version. Removing it is a major change.
- **Fingerprints.** Changing the input or algorithm of one fingerprint bumps that fingerprint's `version` and no other fingerprint's. Fingerprint values are part of the canonical bytes, so the change also needs a schema minor bump. That follows from the byte rule above, and the fingerprint object keeps its shape. It is never a major bump. A reader comparing across the change sees different versions and treats the values as incomparable.
- **Package SemVer.** A schema major version ships only in a breaking package release, labelled `breaking-change` while the package is at 0.x. A schema minor version ships in a package minor release. A patch release must not change canonical bytes for the same input, except to fix a documented defect that the release notes call out or to follow the Screenplay package update rule under Published contract. This guarantee has no exemption for producer metadata, because package versions are not in the canonical bytes.
- **Published contract.** This page, the [JSON Schema](../../Source/DotNET/Generation/ReportContract/0.4/generation-report.schema.json) and the [pinned conformance vectors](../../Source/DotNET/Generation/ReportContract/0.4/vectors) together form the `0.4` contract. The [`0.5` directory](../../Source/DotNET/Generation/ReportContract/0.5) holds the schema and vectors of reports for printed documents. The `0.3` directory stays unchanged for `0.3` reports. CI runs the vectors and fails when none load. A pinned vector may be regenerated in place without a new schema version only when a Screenplay package update changes the `.play` text and nothing else. Only `source.play`, the `generatedSource` fingerprint, the report digest and the producer-independent bytes containing those values may change, and the commit must say why. Any other byte change to a released directory requires a new schema version and a new directory in its own commit.

Rejected alternatives:

- An integer version bumped on every change. This forces every reader to update for additive changes.
- No schema version, relying on the package version. This couples the report to unrelated releases and fails outside .NET.
- A `$schema` URI as the version. It needs hosted schemas, and it can still be added later as an additive member.
- A schema-declared member order instead of RFC 8785. This needs a custom writer for each type, and external parties cannot verify it with standard tools.
- Writing the same report in several schema versions from one release. This multiplies the test surface for no current consumer.
- Closed enums that fail on unknown values. Every added value would then become a breaking change.

## Before 1.0

| Shape | Evidence | Why freezing it hurts | Proposed direction |
| --- | --- | --- | --- |
| Observation `category` | `GenerationReportProjector.Observation` only emits `operations` or `uncertainty`. Decision 5 defers every `eventModelGap` code | **Strongest reason to wait.** The policy calls reclassifying an existing value major, so naming the first gap code after 1.0 would break the contract. An acceptance criterion of #24 depends on this category | Decide the code table, or state that moving a code out of `uncertainty` is minor |
| Observation `id` | `WithId` hashes the whole canonical observation | Adding an optional member (minor) changes ids (major), so the policy contradicts itself | Hash a fixed, named member list |
| Colliding `meaning` id suffix | `ContentDigest` hashes the entry's content | Same contradiction when a definition gains a member | Same fix, or document it as an exception |
| `generatedSource` in the canonical bytes | The value depends on the Screenplay printer | A printer change in a dependency changes the report bytes even though the report shape has not changed | Review whether to keep the narrow Screenplay package update exception at `1.0` |
| Lineage naming | Facts have `producer.rule`, `inputs` and `lineageEvidence`; observations have `lineage {rule, inputs, evidence}` | One concept has two shapes | Use one `lineage` object |
| `outcome` | Adapters use run dispositions; observations use `conflict` and `unsupported` | One member name has two vocabularies | Rename the adapter member |
| Adapter `disposition` | `Admitted` and `NotApplicable` both become `reportOnly` | It is derived from `outcome` and hides a useful difference | Drop it unless the CLI needs it |
| `cSharp` | Camel-casing of `CSharp` | Awkward permanent wire value | Map it explicitly to `csharp` |
| Enum names from `Generation.Contracts` | `EnumValue` derives the wire text from C# names | Renaming an adapter-facing enum member silently becomes a wire break | The new enum spec detects it; consider explicit wire names |
| `unknown` values | `Classified(Enum.IsDefined(...))` allows it in five members | Readers must handle a value that may never occur | Refuse it, or document it for each member |
| `sliceKind`, step `phase` and `kind` | Open strings from Screenplay | Their vocabulary is not owned here | Document Screenplay as the owner |

The serialization, `major.minor` schema version, independent fingerprint versions, and exclusion of package versions and diagnostic messages from the canonical bytes are settled.

## Test plan for the implementation increment

Specs go under `Source/DotNET/Generation.Specs/for_GenerationReport/` (**proposed**), in the existing `for_`/`when_`/`should_` style.

| Spec | Facts |
| --- | --- |
| `when_permuting_inputs` | `should_produce_identical_canonical_bytes` and `should_produce_identical_fingerprints`, with adapters, contribution facts, projects and diagnostics permuted (parameterized) |
| `when_changing_only_realization` | `should_keep_the_meaning_array`, `should_keep_the_semantic_fingerprint` and `should_change_the_realization_fingerprint`. The parameterized changes are a file value, an evidence range, the evidence strength where placement is unaffected, an adapter version, `FactId` and `SubjectId` renames, and an added realization-only fact |
| `when_evidence_changes_represented_placement` | `should_change_the_meaning_array` and `should_change_the_semantic_fingerprint`. Changing the strength of an `ArtifactSourcePlacementCandidateFact` changes the slice kind, or removes the placement |
| `when_changing_represented_meaning` | `should_change_the_semantic_fingerprint`. The parameterized cases are a renamed event property, a slice kind change with the same slice name, and a reordered enum value |
| `when_realization_files_are_absent_or_present` | `should_produce_the_same_meaning_array` and `should_keep_the_semantic_fingerprint`, for a query (performer), a command with and without produces (handler), and a reducer rule. Only the realization fingerprint moves |
| `when_projecting_lineage` | `should_list_each_final_direct_and_derived_fact_once`, `should_resolve_every_input_by_fact_id`, `should_link_observations_directly_and_through_lineage` and `should_keep_mixed_slice_fallback_evidence` |
| `when_snapshot_diagnostics_aggregate_record_diagnostics` | `should_attribute_each_copy_to_its_adapter_stage` and `should_not_emit_a_host_duplicate`. The cases are the shape `DotNetAdapterRunner` produces, plus a genuine host diagnostic |
| `when_several_adapters_fail` | `should_keep_one_observation_per_adapter_producer`. Two adapters raise the same runner code, and the adapter appears only in the message |
| `when_identities_are_unsafe` | `should_refuse_emission`, `should_return_no_bytes` and `should_return_the_unchanged_definition`. The parameterized cases are a rooted or drive or `..` realization file, a non-NFC subject, control characters, a duplicate `FactId` across adapters, and a dangling input |
| `when_excluding_prose_and_host_paths` | `should_not_contain_messages_explanations_or_probe_descriptions` (sentinel strings in every prose field), plus `should_keep_canonical_bytes_and_every_fingerprint` when only prose changes |
| `when_ordering_collections` | `should_keep_ordered_arrays_in_authored_order` and `should_sort_set_like_arrays`, including arrays nested in `meaning[].definition` |
| `when_generating_a_report` | `should_return_the_same_definition_as_generate` |
| `when_classifying_facts` | `should_classify_every_fact_family` and `should_map_every_known_disposition` (reflection over `GenerationFact` subtypes) |
| `when_reading_conformance_vectors` | Reproduce the three pinned files and recompute the fingerprints from them. Fail when no vectors load. |
| `when_validating_against_the_json_schema` | Accept the vectors, reject mutations of the current shape, and keep the defined wire enum values aligned with C#. |
| `when_writing_canonical_json` | `should_round_trip_through_an_rfc8785_canonicalizer` |

The vectors also check that changing the Generation package version does not change the canonical bytes or fingerprints: local runs and CI’s `9999.0.0` build compare against the same files. `when_generating_a_report` covers the separate `Producer` metadata.

The gate is to build and run the specs for `Generation` and `Generation.Specs`, plus `dotnet pack` with package validation against `0.16.0`.

The work should be delivered in this order:

1. Contracts and classification.
2. The one-pass refactor, covered by the `Generate` regression specs.
3. The meaning and realization projectors.
4. The writer, fingerprints and vectors.
5. The JSON Schema and docs.

## Decisions

Decisions 1 to 11 were decided 2026-12-20 by the owner's delegate, L0.

1. **Meaning source and ESM.** Project meaning from the verified `ApplicationSyntax` with file references removed. ESM binding is deferred in v1 and remains a possible minor-version addition. (doc recommendation)
2. **Versioning.** Accept the `"major.minor"` string `schemaVersion` and the additive-minor policy above. (doc recommendation)
3. **Encoding.** RFC 8785 is the canonical encoding. (doc recommendation)
4. **Partial lowering.** `PartiallyLowered` maps to `represented` plus an explicit loss observation. (doc recommendation)
5. **Classification tables.** Keep the purpose-by-family table as drafted, and add no `eventModelGap` entries until a later decision names the `GEN` codes. (conservative default)
6. **Duplicate identities and unlocated ranges.** The report refuses duplicate `FactId` values, including across adapters. An authored range without a `SourceFileIdentity` omits `file`. (doc recommendation)
7. **Meaning definition type.** `definition` is a generic immutable value tree in v1. (doc recommendation)
8. **Producer versions.** Package versions stay out of the canonical bytes, so a patch release cannot change the bytes for identical input. They are returned as `GenerationReportResult.Producer`. (doc recommendation)
9. **Reader.** v1 ships only the writer, the JSON Schema and vectors, with no public reader. (doc recommendation)
10. **Contract location.** The JSON Schema and vectors live in this repository. The CLI envelope fragment is registered under the schema constant `cratis.screenplay.generation.report`. (doc recommendation; fragment name is a conservative default)
11. **Imperative production.** A command lowered only through its file-backed handler stays out of meaning, as in the current design. (doc recommendation)
12. **Name collisions.** Declarations of one kind with the same name in a slice do not refuse the report. Identical entries collapse to the plain id, and distinct entries get a content-digest suffix. Ordinal and subject-based suffixes were rejected, because the first can move an id to another declaration and the second would let a namespace rename move `semantic`.

### Omissions (issue #200)

13. **Schema version.** Omissions are published as `0.4` rather than only on the .NET result, so a saved report shows what `meaning` lacks. A report for a document another generator printed has its own minor version, `0.5`.
14. **A report without `generatedSource`.** Such a report has a separate public type, `PrintedDocumentReport`, so `GeneratedSource` on the current types stays non-nullable.
15. **Omissions and fingerprints.** `omissions` is covered only by `reportBytes`, so `semantic`, `realization` and `generatedSource` stay equal to their `0.3` values. A content digest per omission was rejected because it would tie the contract to the compiler's syntax serialization.
16. **Validation rules.** `meaning` keeps `{property, predicate, message?}` for a named rule with a path operand and default severity. Every other form is listed as omitted.
17. **What counts as an omission.** Syntax is represented, omitted or excluded, as described under [Omissions](#omissions). Listing excluded syntax would put an entry on nearly every report and hide the real ones.

18. **Printed documents.** The caller states the links, and `linkBasis` says so, because Generation did not lower the facts and cannot know them. Matching by name alone was rejected: it would present a guess as a fact.

#### Reader check

Before `0.4`, the default branches of these repositories were searched for readers of the report JSON:

| Repository | Commit | Use |
| --- | --- | --- |
| `Cratis/cli` | `152ff3d9` | Writes `CanonicalBytes` unchanged and prints `SchemaVersion` from the .NET object |
| `Cratis/Screenplay.CritterStack` | `08b6b65` | Returns the .NET result; its sample writes the bytes |
| `Cratis/Stage` | `29a97b403` | None found |
| `Cratis/Screenplay` | `586ab2a40` | None found |
| `Cratis/Prologue` | `c5fbdb3` | None found |
| `Cratis/Arc` | `b12506767` | Uses the package; no report call found |

Two internal repositories of the organization showed no use either. None of the searched code parses the report JSON or validates it with a JSON Schema. The check has limits: two code searches were rate limited, the local search covered only the repositories above at those commits, and readers outside the organization are unknown.

## Review record

An independent reviewer checked this design in two rounds. Each finding below was verified against the source on `main` (and Screenplay v7.31.0) before it was resolved.

| # | Finding | Resolution |
| --- | --- | --- |
| 1.1 | Screenplay already exposes `ExecutableSemanticModel.Revision`, but the verifier returns syntax | Claim corrected. ESM binding is deferred in v1, with reasons, and remains a possible minor-version addition (decision 1) |
| 1.2 | Semantic invariance was overstated: evidence strength drives placement | The guarantee is now conditional on unchanged represented meaning. Tests cover both sides |
| 1.3 | RFC 8785 does not sort arrays, and meaning ids lacked a concept scope | Every array is classified as ordered or set-like, and unclassified arrays are refused. Concepts use `concept:<Name>` |
| 1.4 | Mixed-slice fallback evidence and the runner's adapter attribution were lost | Added `lineageEvidence`, lineage `evidence` and a typed observation `producer` that is part of the id |
| 1.5 | A fingerprint version bump conflicted with the schema rule, and the prose test conflicted with the exclusion | A fingerprint change also needs a schema minor bump. Prose changes keep the bytes and every fingerprint |
| 2.1 | `AdapterRunSnapshot.Diagnostics` already contains copies of the record diagnostics | Copies are reconciled by `Canonical.Diagnostic` key and attributed to their record stage. Only unmatched entries are `host` |
| 2.2 | Command reads, reducer rules, enum values and numbers, and the slice kind were unspecified | Added order and keys for each, `{name, number?}` enum entries, and a required `sliceKind` |
| 2.3 | The command handler is created only from a file | File-only handler and performer wrappers and the reducer rule file are stripped. Added a test for absent and present files (decision 11) |
| 2.4 | Package versions broke "same input, same bytes" on patch releases, and attachment contents are optional | Package versions moved out of the canonical bytes into `GenerationReportResult.Producer`. The ESM note now says attachments are optional |
