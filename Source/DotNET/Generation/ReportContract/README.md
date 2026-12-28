# Generation report contract

The Cratis Screenplay generation report is a preview. A release writes one
schema version for each kind of report:

| Report | Schema | .NET type |
| --- | --- | --- |
| A document Generation generated | [`0.4`](0.4/generation-report.schema.json) | `GenerationReport` |
| A document another generator printed | [`0.5`](0.5/generation-report.schema.json) | `PrintedDocumentReport` |

`0.5` does not replace `0.4`. Use the JSON Schema to check producer output or a
report whose version you already know. Preview readers accept only exact `0.x`
versions they know. A tolerant reader that accepts a later minor version must
not use an older exact-version schema to reject that version.

The [`0.3` schema](0.3/generation-report.schema.json) and
[vectors](0.3/vectors) remain for `0.3` reports. `0.4` adds `omissions`.

## What differs in 0.5

- `linkBasis` is always `callerStated`: the caller of the reporter says which
  declaration represents a fact, and Generation only checks that it exists once.
- `fingerprints.generatedSource` is absent when no document was printed.
- A fact can have `omission`, the `id` of an omission without a `part`, instead
  of `meaning`. The schema does not enforce that only one of them is present.
- `rules` is always empty.
- Observation `GEN0112` names a fact that the caller did not explain.
- The omission `application#uncheckedSyntax` means that the report could not
  look for syntax that is newer than this package.

The [design](../../../../Documentation/design/realization-report.md#reports-for-printed-documents)
has the rules for links, dispositions and unknown syntax.

## Read the vectors

Each [`0.4` case](0.4/vectors) and [`0.5` case](0.5/vectors) includes three
files. The `0.5` case `without-document` has no `source.play`.

| File | Contents |
| --- | --- |
| `report.json` | Exact RFC 8785 canonical report bytes: UTF-8 without a BOM or trailing newline. |
| `source.play` | Exact UTF-8 bytes of the generated Screenplay source. |
| `report.sha256` | The lowercase hexadecimal SHA-256 of `report.json`, followed by LF. |

Recompute the fingerprints using the algorithms, versions and prefixes in the
[design's fingerprint table](../../../../Documentation/design/realization-report.md#fingerprints):

- `realization`: SHA-256 of its prefix and LF, then the RFC 8785 encoding of the
  object with `adapters`, `facts`, `observations`, `projects` and `rules` from the report.
- `semantic`, when present: SHA-256 of its prefix and LF, then the RFC 8785 encoding
  of the report's `meaning` array.
- `generatedSource`: SHA-256 of `source.play` verbatim, without a prefix or normalization.
- `reportBytes`: SHA-256 of `report.json` verbatim, without a prefix.

The schema checks document shape, not array order, link resolution, content
digests or NFC normalization. It also does not enforce that concept `values`
appears exactly for `Enum` concepts or that `meaning` appears exactly when
`fingerprints.semantic` does, or the same for `omissions`. The `0.4` vectors come from
input that has no omissions; the specs check a written report with omissions
against the `0.4` schema. See the [report design](../../../../Documentation/design/realization-report.md)
for those rules. The vector inputs are this repository's C# fixtures. Other
implementations can use the vectors to test reading and fingerprinting, not projection.

## Regenerate deliberately

From the repository root, set `GENERATION_REPORT_VECTORS_OUTPUT` to an absolute
path for a new directory under `.ai-work/`. Run the specs filtered to
`FullyQualifiedName~when_reading_conformance_vectors`. They write the actual
files to that directory and still assert against the pins. Review the output
before copying any files into the contract directory. Unset the variable and
run the report specs again to verify the pinned contract.

For `0.5`, run the specs filtered to `FullyQualifiedName~when_reading_printed_document_vectors`.
They always write the actual files to `printed-document-vectors` in the build output of the specs.

A pinned vector may be regenerated in place without a new schema version only
when a Screenplay package update changes the `.play` text and nothing else.
Only `source.play`, the `generatedSource` fingerprint, the report digest and
the producer-independent bytes containing those values may change, and the
commit must say why. Any other byte change to a released directory requires a
new schema version and a new directory in its own commit.
