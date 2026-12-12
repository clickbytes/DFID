# DFID.Sim agent handoff

Work from the sim directory of the DFID checkout. The user authorized this CLI research sandbox inside DFID. The parent science and evidence limits remain in force. Read README.md, ../docs/RESEARCH-PROGRAMME.md and ../docs/SIMULATOR-PLAN.md first. Scientific semantics live in ../docs/TEMPORAL-RECONSTRUCTION.md and ../docs/FINGERPRINTS.md. See ../docs/DEPENDENCIES.md and ../docs/GRAPH-PLAN.md before integration. Keep documentation and code in English. Keep the engine console-only. Do not change sibling repositories, duplicate upstream solvers or promote software checks to research gates.

## Resume here

Follow the [implementation and research flow](../docs/IMPLEMENTATION-FLOW.md). Start at I01 and use I02 and I03 as independent follow-ups.

1. Run ./verify.sh and ./experiment.sh runs/baseline in a fresh directory. Confirm all six virtual times against README and verify SHA256SUMS. Preserve the baseline. Record the SDK, code digest and any discrepancies.
2. Current baseline includes S01 geometry and S02 synthetic controls. M01–M03 are simplified and M05 counts one projection workload. No noisy inference, real telescope, actual accelerator backend, model calibration, evolution or fingerprint ranking exists. Keep the synthetic and measured labels distinct.
3. Next implement S03 using the frozen proposal in the research programme. First add versioned observation and estimate formats alongside legacy files. Add an injected independent noise source to Simulation, a probability estimator and Brier evaluator to Application, and thin CLI adapters. Keep noiseless probe behavior unchanged. Separate CLI file persistence from command selection before expanding commands.
4. Test symmetry at probe 0.5, finite probabilities at extreme inputs, rejection of invalid variance, null versus zero, reproducibility, independent streams, shuffled controls and absence of truth in inference inputs. Retain the current regression tests. Use only development seeds while tuning. Save a versioned protocol before opening held-out results.
5. The next independent machine task is M02 bounded queues. Preserve the current unbounded replay as a versioned baseline. Add backpressure, resource-specific occupancy and a hand-derived two-tile blocked schedule. Check for deadlock and conservation of reads, writes and completions. Never calibrate concurrent execution against a sequential host loop.
6. End each increment with a clean Release build, tests and a reproducible run. Record commands, changed files, thresholds, failures, open risks and next task in a dated run report. Keep simulated nanoseconds apart from host measurements. Recheck that documents and any new schemas agree with emitted files.

## Code navigation

- Core/Contracts.cs owns shared values and validation. No outgoing project references.
- Application/Experiments.cs owns use cases and consumed interfaces.
- Simulation/SheetProjector.cs generates the static scene and projection. StaticAlignedGeometry.cs handles geometric timing independently.
- Machine/Replay.cs owns cost and scheduling. It cannot depend on the astronomical implementation.
- Cli/Program.cs wires operations. Files.cs owns JSON settings and fixture mapping. All five folders are under src.
- tests/check.py drives the executable, checks direct project references and runs negative controls. Update the allowlist deliberately if a boundary changes.

Keep one reason to change per component. Use batch-level contracts. Avoid exposing device handles, file paths or serializer settings in Core. A fixed seed is reproducible within a recorded runtime. Retain raw fixtures across runtime upgrades. Treat scenarios as trusted local files and keep paths within disposable run directories. The current CLI separates inputs by convention and tests. It provides no process sandbox.

Optional Git references are under `../references/`. See the checkout commands and reading order in [Dependencies](../docs/DEPENDENCIES.md). Keep them read-only and preserve their pinned revisions.
