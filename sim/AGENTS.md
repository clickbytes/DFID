# DFID.Sim agent handoff

Work from the sim directory of the DFID checkout. The user authorized this CLI research sandbox inside DFID. The parent science and evidence limits remain in force. Read README.md, ../docs/RESEARCH-PROGRAMME.md and ../docs/SIMULATOR-PLAN.md first. Scientific semantics live in ../docs/TEMPORAL-RECONSTRUCTION.md and ../docs/FINGERPRINTS.md. See ../docs/DEPENDENCIES.md and ../docs/GRAPH-PLAN.md before integration. Keep documentation and code in English. Keep the engine console-only. Do not change sibling repositories, duplicate upstream solvers or promote software checks to research gates.

## Resume here
The [C8 scene transfer pilot](../docs/SCENE-TRANSFER-RESULTS.md) tests the C7 recommendation on tilted sheets, shells and transverse bands. Seeds 130000–130015 are open for regression.
The [C7 cost frontier](../docs/COST-FRONTIER-RESULTS.md) reuses the C3 allocation model at four total budgets. Seeds 120000–120015 are open for regression.
The [C6 epoch uncertainty pilot](../docs/EPOCH-UNCERTAINTY-RESULTS.md) propagates synthetic position, velocity and evolution variance. Replay with `python3 tests/epoch_uncertainty.py` from sim.
The [C5 coverage audit](../docs/STRATIFIED-COVERAGE-RESULTS.md) compares pointwise intervals by scene and density. Seeds 100000–100031 are open for regression.
The [C4 results](../docs/OVERLAP-RESULTS.md) quantify the uncertainty of a difference of two means with partially shared calibration. Replay with `python3 tests/overlap.py` from sim.
The [C3 results](../docs/NOISE-RESULTS.md) test the C1 designs under independent noise at a fixed field budget. Replay with `python3 tests/noise.py` from sim. Seeds 82000–82031 are open for regression.

Start with the [0.4 preview report](../docs/SPRINT-V04.md) and [C1/C2 protocol](../docs/RESOLUTION-PROTOCOL.md). Run `./verify.sh` and `python3 tests/resolution.py --full` from sim. Seeds 81000–81007 are open for regression only. Preserve the fixed-detector control and the fine reference field. Freeze a separate protocol before C3.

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
