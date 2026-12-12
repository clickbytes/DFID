# DFID.Sim agent handoff

Work from the sim directory of the DFID checkout. The user authorized this CLI research sandbox inside DFID. The parent science and evidence limits remain in force. Read README.md, ../docs/RESEARCH-PROGRAMME.md and ../docs/SIMULATOR-PLAN.md first. Scientific semantics live in ../docs/TEMPORAL-RECONSTRUCTION.md and ../docs/FINGERPRINTS.md. See ../docs/DEPENDENCIES.md and ../docs/GRAPH-PLAN.md before integration. Keep documentation and code in English. Keep the engine console-only. Do not change sibling repositories, duplicate upstream solvers or promote software checks to research gates.

## Resume here

Start with the [C1–C8 report and original build references](../docs/V04-RESULTS.md). The [release index](../releases/README.md) links the preview 2 executable, sources, evidence and checksums. Run `./verify.sh` from sim. Run the two repository-level checks after building.

```sh
python3 ../tools/check_depth_channel_design.py --simulate --cli ./dfid
python3 ../tools/check_fingerprint_covariance.py
```

For the proposed v0.5 spectral replication, read the [count protocol](../docs/SPECTRAL-COUNT-PROTOCOL.md) and [development stream audit](../docs/COUNT-STREAM-AUDIT.md). Use only labels 150000–150007 for development. Reserve 151000–151007 for the reviewed evaluation path. Never inspect their stream prefixes during development. Follow the [four-word sampling layout](../docs/COUNT-SAMPLING.md) and match all eight [development record hashes and pair decisions](../docs/COUNT-DEVELOPMENT.md) before evaluation review. F051 uses only one word per block for its separate diagnostic.

All C-series cases have been opened. Use these ranges for regression only.

| Study | Seed range | Additional replay |
|---|---|---|
| C1–C2 | 81000–81007 for C1, exhaustive 16-bit binary control for C2 | `python3 tests/resolution.py --full` |
| C3 | 82000–82031 | `python3 tests/noise.py` |
| C4 | 90000–98191 | `python3 tests/overlap.py` |
| C5 | 100000–100031 | `python3 tests/stratified_coverage.py` |
| C6 | 110000–118191 | `python3 tests/epoch_uncertainty.py` |
| C7 | 120000–120015 | `python3 -B tests/cost_frontier.py` |
| C8 | 130000–130015 | `python3 tests/scene_transfer.py` |

Preserve the fixed-detector C1 control and the fine reference field. C8 limits how broadly the C7 detector choice transfers. The [mixed-channel plan](../docs/DEPTH-CHANNEL-PILOT-PLAN.md) is a draft with unopened evaluation cases. The [fingerprint evidence plan](../docs/FINGERPRINT-EVIDENCE-PLAN.md) documents the existing synthetic OBS audit and admission requirements for a future physical study.

For the baseline, read the [0.3.0 decisions](../docs/SPRINT-V03.md). B1–B9 are implemented, including negative decisions. Run `./verify.sh` and `./depth.sh runs/repeat-03`. Keep seeds 62000–62031, 66000, 67000–67004, 71000–71599 and 74000–74039 for regression only. Hardware captures stay frozen. Use `experiment compare` for new exploratory scenes. PlaneEstimates borrows observed values while fitting and scoring. Keep target arrays unchanged until replay is complete. Machine policy cannot change observation noise.

For earlier investigations start with [the A1–A5 results](../docs/SPRINT-V02.md). Run `./volume.sh runs/replication` after verification. Both volume studies and A1 holdouts are open. Preserve the negative matched-precision and CPU results. VolumeGenerator owns the synthetic fields, VolumeReadings is the blind input, VolumeInference estimates slab means, and VolumeAudit scores them. ExperimentCommands connects these operations to the console.

Read the [implementation and research flow](../docs/IMPLEMENTATION-FLOW.md) and [reviewed evidence](evidence/2026-12-12/REPORT.md). The first implementation pass reaches I09 with an abstention on hardware ranking.

1. Run `./verify.sh`, then `./research.sh replay runs/review` with a fresh directory. Check `(cd runs/review && sha256sum --quiet -c SHA256SUMS)`. Review all decisions, not just exit codes.
2. Use `./research.sh development runs/dev` for changes. Preserve historical evidence. The S03 and M06 holdouts have been opened. Any new fitted model requires a new frozen protocol and untouched evaluation set. CI reuses the recorded M06 samples.
3. For scientific work, maintain the S04 v2 independent-stream regression. The v1 mask was biased. Expose only one chosen ablation to blind inference. S05 and S06 are evaluation contracts for approved inputs. S07 requires independent data permission, tracer and calibration review. Follow [ARCHIVE.md](../docs/ARCHIVE.md).
4. For machine work, review [A1](../docs/MEMORY.md) before trying padded strides or smaller placement tiles. Specify a new decision rule and holdouts before collecting measurements. The concurrent profiles, storage and placement costs remain uncalibrated. No ranking is supported.
5. For each change, define acceptance and failure tests, review the diff, run the full suite, record the command, version, assumptions and unresolved issues. Merge locally on main after review. Keep documentation, replay evidence and physical claims distinct.

## Code navigation

- Core/Contracts.cs owns shared values and validation. No outgoing project references.
- Application holds the inference and evaluation contracts. See ProbeStudy, InstrumentStudy, ForecastAudit, RankAudit and ArchiveAudit.
- Simulation/SheetProjector.cs generates the static scene and projection. StaticAlignedGeometry.cs handles geometric timing independently.
- Machine/Replay.cs preserves v1. BoundedReplay.cs, PlacementStudy.cs and Acquisition.cs cover queues, locality and stream timing. It cannot depend on the astronomical implementation.
- Cli/Program.cs wires operations. Files.cs owns JSON settings and fixture mapping. All five folders are under src.
- tests/check.py drives the executable, checks direct project references and runs negative controls. Update the allowlist deliberately if a boundary changes.

Keep one reason to change per component. Use batch-level contracts. Avoid exposing device handles, file paths or serializer settings in Core. A fixed seed is reproducible within a recorded runtime. Retain raw fixtures across runtime upgrades. Treat scenarios as trusted local files and keep paths within disposable run directories. The current CLI separates inputs by convention and tests. It provides no process sandbox.

Optional Git references are under `../references/`. See the checkout commands and reading order in [Dependencies](../docs/DEPENDENCIES.md). Keep them read-only and preserve their pinned revisions.

## Release handoff

Use the [repository release index](../releases/README.md) for public deliverables and checksums. Link to the repository and its release assets when reporting published work.
