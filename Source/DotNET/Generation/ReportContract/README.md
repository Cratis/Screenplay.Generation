# Generation report contract

The Cratis Screenplay generation report schema `0.4` is a preview. Use the
[JSON Schema](0.4/generation-report.schema.json) to check producer output or a
report whose version you already know. Preview readers accept only exact `0.x`
versions they know. A tolerant reader that accepts a later minor version must
not use an older exact-version schema to reject that version.

The [`0.3` schema](0.3/generation-report.schema.json) and
[vectors](0.3/vectors) remain for `0.3` reports. `0.4` adds `omissions`.

## Read the vectors

Each [case](0.4/vectors) includes three files:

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
`fingerprints.semantic` does, or the same for `omissions`. The vectors come from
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

A pinned vector may be regenerated in place without a new schema version only
when a Screenplay package update changes the `.play` text and nothing else.
Only `source.play`, the `generatedSource` fingerprint, the report digest and
the producer-independent bytes containing those values may change, and the
commit must say why. Any other byte change to a released directory requires a
new schema version and a new directory in its own commit.
