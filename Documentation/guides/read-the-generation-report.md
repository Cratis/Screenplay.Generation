---
title: Read the generation report
description: Trace generated Screenplay declarations and omissions to their source facts, and compare or store reports from different runs.
---

Use the generation report to answer which adapters ran, which facts reached the
`.play` file, and what Generation left out. For an immediate warning or error,
read the generation diagnostics. Use the report when you need to follow that
finding back to the contributing facts or evidence, or compare it with another run.

## Generate a report

Pass an admitted `AdapterRunSnapshot` and the same `ScreenplayGenerationOptions`
you would pass to `Generate`. See [Build a source adapter](build-source-adapter.md)
for how a .NET host obtains the snapshot. `GenerationReportOptions` has no settings yet.

```csharp
var result = new ScreenplayDefinitionGenerator().GenerateReport(
    snapshot, options, new GenerationReportOptions());

if (!result.Refusals.IsEmpty)
{
    foreach (var refusal in result.Refusals)
    {
        Console.Error.WriteLine($"{refusal.Code}: {refusal.Message}");
    }

    return;
}

var report = result.Report!;
```

A refusal means `Report` is null and `CanonicalBytes` is empty. The result still
contains `Definition`, the same definition ordinary generation would return.
Check `Definition.IsSuccess` separately: a report can be available even if the
generated document failed verification. In that case it has no `meaning` or
`fingerprints.semantic`.

## Report on a document you printed yourself

If your own generator prints the `.play` file, use `PrintedDocumentReporter`.
Pass the exact text, your adapter, the facts it read and your diagnostics. Admit
the facts first: the report states that they are admitted.

```csharp
var result = new PrintedDocumentReporter().Report(new PrintedDocumentReportInput
{
    Source = playText,
    Adapter = adapterDescriptor,
    Facts = facts,
    Diagnostics = [new() { Stage = GenerationReportStage.Lowering, Diagnostic = diagnostic }],
    Links =
    [
        new()
        {
            Fact = new() { Value = "event:OrderPlaced" },
            Kind = "event",
            Path = ["Sales", "Orders", "Place"],
            Name = "OrderPlaced"
        }
    ],
    ProvenanceOnly = [new() { Value = "placement:OrderPlaced" }]
});
```

Links say which declaration in the document represents a fact. A link has the id
of the fact, the kind of the declaration as the report writes it, such as
`event`, the names of its module, features and slice as `Path`, and its name.

Explain every fact: with a link to the declaration that represents it, a
diagnostic that names it and has an `Outcome`, or an entry in `ProvenanceOnly`.
Several facts can link to one declaration. A fact you do not explain is
`unresolved`, and the report names it in an observation with code `GEN0112`. Do
not list a fact in `ProvenanceOnly` only to avoid that.

A link that does not match the document refuses the report. Kind, path and name
must match exactly. Leave `Path` empty for a concept, type or policy at the top
of the document.

Set `Source` to null when your generator printed nothing. If the text does not
compile, or the canonical printer would print it differently, you still get a
report, but without `meaning`, and linked facts are `unresolved`.

These reports use schema `0.5`. Their `linkBasis` is `callerStated`, because the
links are your statement. A fact whose declaration `meaning` does not carry, such
as a policy, has `omission` instead of `meaning`. If `omissions` has
`application#uncheckedSyntax`, the reporter could not look for syntax newer than
the Generation package, so the list may be incomplete.

If the evidence has line numbers but no file, set `SourceContext` on each
`DotNetProjectCompilation`, using `DotNetSourcePaths.Create`. `SourceRoot` alone
does not put file paths in the report.

## Trace a fact

In the [example report](#example-report), the fact `event:AccountOpened` has
`disposition: represented`. Its `meaning` points to an event declaration in the
report's `meaning` array. The legacy document `legacy-1` is `notRepresented`.
Observation `GEN0004` lists that fact under `facts` and locates the omission in
`Student.cs` in project `Students/Students`. The event is still represented even
though the document could not be lowered.

Look up fact references by `facts[].id`. A derived fact lists the rule that
produced it, the input fact IDs, and the lineage evidence. An observation can
also carry `lineage.inputs` in addition to its direct `facts` references.

| Fact disposition | What happened |
| --- | --- |
| `represented` | Generation lowered the fact in whole or in part. Check linked observations for any loss. |
| `reportOnly` | Generation kept the fact as provenance rather than lowering it. |
| `notRepresented` | Generation omitted the fact and produced a diagnostic. |
| `unresolved` | A conflict prevented Generation from resolving the fact. For a [printed document](#report-on-a-document-you-printed-yourself) it can also mean that nothing explains the fact, or that the document is not verified. |

## Find what the meaning leaves out

`meaning` does not carry every part of the verified document. The `omissions`
array lists what it leaves out, such as a policy, a projection or a command's
authorization. It is present, and possibly empty, exactly when `meaning` is.

Each entry has an `id`, the owning `declaration`, its `kind` and, when only a
part of the declaration is left out, a `part`. A command that states
authorization is listed as
`command:Sales.Orders.Place.PlaceOrder#authorize`.

An entry without `part` means the whole declaration is missing from `meaning`.
`declaration` is the meaning ID when the declaration has a meaning entry.

An omitted declaration is still in the `.play` file. A projection, for example,
is printed in full, but `meaning` has no entry for it.

An omission is not the same as `notRepresented`. A disposition says whether a
source fact reached the `.play` file. An omission says that something in the
`.play` file is not described by `meaning`, and in a `0.4` report no fact links to
it. It records presence, not content: changing one policy into another does not
change the list.

## Compare two runs

Compare a fingerprint's `value` only with the same fingerprint from another
run, and only when both `algorithm` and `version` match. If either differs, the
values are not comparable. An absent semantic fingerprint is not a match.

| Fingerprint | What a match tells you |
| --- | --- |
| `fingerprints.semantic` | The verified declarations in `meaning` are the same. The runs can still differ in omitted parts, losses or provenance. |
| `fingerprints.realization` | The adapter records, facts, observations, projects, and derivation rules are the same. |
| `fingerprints.generatedSource` | The generated `.play` text has the same UTF-8 bytes. |
| `ReportBytes` on the result | The entire canonical JSON has the same bytes. This digest is not a field in that JSON. |

A matching semantic fingerprint covers `meaning` only, so compare `omissions`
too. If either report has a non-empty list, only a matching
`fingerprints.generatedSource` shows that the omitted parts are the same.
No fingerprint inside the report covers `omissions`; `ReportBytes` does.

## Display diagnostic messages

For a person reading the report, look up `result.Presentation` entries by
`ObservationId` and show their `Message` alongside the corresponding observation.
An observation is a group, not one diagnostic: diagnostics that differ only in
their message share one observation, which then has several messages. The messages
are only in `Presentation`, so storing the canonical bytes alone loses them.

Use the observation's structured fields for links and classification rather than
parsing the message. The messages are not canonical and may contain host paths.
Review or redact them before sharing.

## Store the report

Persist `result.CanonicalBytes` exactly as returned, for example with
`File.WriteAllBytes(reportPath, result.CanonicalBytes.ToArray())`. Never
re-serialize `Report` or pretty-print the bytes before saving them: that would
not preserve the bytes covered by `ReportBytes`. Keep producer package versions
from `result.Producer` separately if you need them.

## Check the preview contract

Schema `0.x` is a preview. A minor version may change the shape, so a reader
should accept only exact `0.x` versions it knows. This guide covers `0.4`, and
`0.5` for [printed documents](#report-on-a-document-you-printed-yourself); the
`v0.46.1` release emits `0.3`. The `0.3` JSON Schema rejects a `0.4` report.

Use the [0.4 JSON Schema](https://github.com/Cratis/Screenplay.Generation/blob/main/Source/DotNET/Generation/ReportContract/0.4/generation-report.schema.json)
to check the shape of `0.4` reports and the
[pinned vectors](https://github.com/Cratis/Screenplay.Generation/tree/main/Source/DotNET/Generation/ReportContract/0.4/vectors)
to test a reader. See the [report contract](../design/realization-report.md)
for fingerprint inputs and rules beyond shape validation.

## Example report

This report is formatted for reading. Save the original bytes when storing a report.

```json
{
  "adapters": [
    {
      "category": "applicationFramework",
      "considered": true,
      "disposition": "reportOnly",
      "executed": true,
      "id": "critter-stack",
      "outcome": "admitted",
      "probeEvidence": [],
      "probed": true,
      "sourceLanguage": "sourceIndependent",
      "version": "1.0.0"
    }
  ],
  "facts": [
    {
      "disposition": "represented",
      "evidence": {
        "adapter": {"id": "critter-stack", "version": "1.0.0"},
        "source": {
          "document": "authored",
          "endColumn": 1,
          "endLine": 1,
          "startColumn": 1,
          "startLine": 1
        },
        "strength": "exact"
      },
      "family": "artifact",
      "id": "event:AccountOpened",
      "meaning": "event:Accounts.Accounts.Open.AccountOpened",
      "origin": "direct",
      "producer": {"adapter": {"id": "critter-stack", "version": "1.0.0"}},
      "purpose": "businessMeaning",
      "realizationFiles": ["Accounts/Open/AccountOpened.cs"],
      "subject": "dotnet://Banking/Events.AccountOpened"
    },
    {
      "disposition": "notRepresented",
      "evidence": {
        "adapter": {"id": "critter-stack", "version": "1.0.0"},
        "source": {
          "document": "authored",
          "endColumn": 105,
          "endLine": 5,
          "file": {"path": "Student.cs", "project": "Students/Students"},
          "startColumn": 83,
          "startLine": 5
        },
        "strength": "exact"
      },
      "family": "artifact",
      "id": "legacy-1",
      "origin": "direct",
      "producer": {"adapter": {"id": "critter-stack", "version": "1.0.0"}},
      "purpose": "businessMeaning",
      "realizationFiles": ["Student.cs"],
      "subject": "dotnet://Students/Students/Students.Student"
    },
    {
      "disposition": "notRepresented",
      "evidence": {
        "adapter": {"id": "critter-stack", "version": "1.0.0"},
        "source": {
          "document": "authored",
          "endColumn": 105,
          "endLine": 5,
          "file": {"path": "Student.cs", "project": "Students/Students"},
          "startColumn": 83,
          "startLine": 5
        },
        "strength": "exact"
      },
      "family": "artifactPlacement",
      "id": "placement",
      "origin": "direct",
      "producer": {"adapter": {"id": "critter-stack", "version": "1.0.0"}},
      "purpose": "businessMeaning",
      "realizationFiles": [],
      "subject": "dotnet://Students/Students/Students.Student"
    },
    {
      "disposition": "represented",
      "evidence": {
        "adapter": {"id": "critter-stack", "version": "1.0.0"},
        "source": {
          "document": "authored",
          "endColumn": 1,
          "endLine": 1,
          "startColumn": 1,
          "startLine": 1
        },
        "strength": "exact"
      },
      "family": "artifactPlacement",
      "id": "placement:AccountOpened",
      "meaning": "event:Accounts.Accounts.Open.AccountOpened",
      "origin": "direct",
      "producer": {"adapter": {"id": "critter-stack", "version": "1.0.0"}},
      "purpose": "businessMeaning",
      "realizationFiles": [],
      "subject": "dotnet://Banking/Events.AccountOpened"
    }
  ],
  "fingerprints": {
    "generatedSource": {
      "algorithm": "play-utf8-sha256",
      "value": "963a0bfea1cd7d00734fc897bef5e970660ad95979ab51d50924d2ba297d2297",
      "version": 1
    },
    "realization": {
      "algorithm": "realization-jcs-sha256",
      "value": "b79606503035ee52fb60d37968ffe456db7722b67fc073fd38db5ae198c14f5d",
      "version": 2
    },
    "semantic": {
      "algorithm": "meaning-jcs-sha256",
      "value": "1f1e95022210223083a67286cf73f45cc30792c6b58bc2a3538fb687a5c93909",
      "version": 1
    }
  },
  "meaning": [
    {
      "definition": {"properties": []},
      "id": "event:Accounts.Accounts.Open.AccountOpened",
      "kind": "event",
      "sliceKind": "stateChange"
    }
  ],
  "observations": [
    {
      "category": "uncertainty",
      "code": "GEN0004",
      "disposition": "notRepresented",
      "facts": ["legacy-1", "placement"],
      "id": "a00c4949e22a4e4249bb13e9e01f4ee4c047d2457187d414f27da53e722a0e54",
      "outcome": "unsupported",
      "producer": {"stage": "lowering"},
      "purpose": "businessMeaning",
      "severity": "warning",
      "source": {
        "document": "authored",
        "endColumn": 105,
        "endLine": 5,
        "file": {"path": "Student.cs", "project": "Students/Students"},
        "startColumn": 83,
        "startLine": 5
      },
      "subject": "dotnet://Students/Students/Students.Student"
    },
    {
      "category": "uncertainty",
      "code": "TEST0001",
      "disposition": "reportOnly",
      "facts": ["event:AccountOpened"],
      "id": "b15e67fd081da91280d69b1f859462f35a6170cc367c86e44e0645f7ecdfe594",
      "producer": {"adapter": {"id": "critter-stack", "version": "1.0.0"}, "stage": "contribution"},
      "purpose": "businessMeaning",
      "severity": "warning"
    }
  ],
  "omissions": [],
  "projects": [{"id": "Students/Students"}],
  "rules": [
    {
      "id": "cratis.screenplay.type-use-binding",
      "inputs": ["event:AccountOpened", "legacy-1"],
      "outputs": [],
      "version": "1.0.0"
    }
  ],
  "schema": "cratis.screenplay.generation.report",
  "schemaVersion": "0.4"
}
```
