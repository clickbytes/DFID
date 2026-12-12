# S07 archive eligibility and held-out tracer replay

**Decision for the M31 candidate on 2026-12-12 — NO_GO.** The pinned GERG revision [records an unresolved LGLBS licence and a line-identification ambiguity](https://github.com/clickbytes/GERG/blob/fb958865da5adeff6cd497fa44f8e31014bd3939/FINDINGS.md#L18-L19). Its [data instructions](https://github.com/clickbytes/GERG/blob/fb958865da5adeff6cd497fa44f8e31014bd3939/data/README.md#L5) describe the checksum list for external files. [Line 10 of that list](https://github.com/clickbytes/GERG/blob/fb958865da5adeff6cd497fa44f8e31014bd3939/data/inputs.tsv#L10) identifies the strict HI moment-1 map, version and SHA-256. These records establish a candidate identity. They leave its data-use permission unresolved. The repository's own licence does not establish permission for the external FITS file.

The [candidate manifest](../sim/protocols/archive/lglbs.json) also lacks an approved calibration, matched input tracer, disjoint fit and test lineages, paired prediction table and permission review. These are gaps in DFID's evidence package. No external data were fetched or scored. The [machine-readable decision](../sim/protocols/archive/lglbs-decision.json) lists all blockers. S07 remains open and no real-world transfer is established.

## Reproduce the decision

Run from `sim` after a Release build.

```sh
p=protocols/archive
./dfid archive audit "$p/lglbs.json" "$p/approvals.json"
./dfid archive replay "$p/synthetic.json" "$p/approvals.json" "$p/synthetic-pairs.json"
python3 tests/archive.py
```

Audit and replay return exit code 0 for a valid NO_GO decision. Check the decision field before consuming scores. The replay path refuses a denied input before opening the pairs file. A digest mismatch, malformed input or invalid pair table exits 2. File access failures exit 1.

## Evidence contract

A trusted reviewer first checks data-use permission for the named source version, the source and calibration digests, units, masked values, region selection and shared observation history. Keep real inputs local under their approved terms. Prepare a calibrated residual table externally with matched regions, common resolution and epoch, recorded model and baseline revisions and a fixed split. Include links to the review evidence in the manifest. Freeze criteria and exclusions before opening test regions. Obtain separate scope approval for real data integration under the [research programme](RESEARCH-PROGRAMME.md).

- The manifest binds the HTTPS source, version, SHA-256, dataset, licence, HTTPS licence evidence, calibration ID and digest, unit, input tracer, withheld tracer, lineage IDs and pair-table digest. Lineage IDs should identify independent acquisition groups. Fit and holdout sets must be disjoint, and the two tracer names must differ. Use the synthetic URI scheme and scope for fixtures only.
- An independently reviewed [catalog](../sim/protocols/archive/approvals.json) binds a single exact manifest SHA-256 to a reviewer, review ID, scope and affirmative permission, calibration and lineage checks. Only the synthetic fixture has an entry today. The scope for a reviewed real input is `archive-residual-replay`. Maintain this file under trusted review independently of candidate data. The CLI trusts the supplied catalog. It cannot authenticate the reviewer, infer legal permission, verify the external files or establish physical independence from labels.
- Input hashes use exact bytes and lowercase SHA-256. The CLI recomputes manifest, catalog and pair-table digests locally. Any change to manifest bytes requires a new review. The reviewer checks upstream raw and calibration hashes separately. Do not copy the synthetic catalog entry into a real study.
- The [synthetic pairs](../sim/protocols/archive/synthetic-pairs.json) illustrate the matched input schema. Each row represents one independent test lineage with a unique region, observed value, positive common uncertainty, candidate prediction and baseline prediction. Every held-out lineage must occur exactly once. Missing or unmatched rows stop this complete-pair replay. Values are already calibrated. Replay never refits models or substitutes zero for missing data.

For each prediction use `z = (prediction − observation) / sigma`. Report the candidate and baseline mean squared standardized residuals, plus the paired mean of `z_baseline² − z_candidate²` with equal weight per region. The four fictional rows yield 0.75 and 2.25 respectively, with paired improvements 3, 3, 1 and −1. The mean is 1.5. This checks arithmetic only. A real study still needs its frozen acceptance criteria, uncertainty analysis and independent tracers before any transfer claim.
