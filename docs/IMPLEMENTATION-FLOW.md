# DFID.Sim implementation and research flow

See the [proposed virtual instrument study](VIRTUAL-INSTRUMENT-PLAN.md) for the next measurement experiments.

See [the 0.3.0 research report](SPRINT-V03.md) for the B1–B9 execution flow and decisions. See [the v0.2 study](SPRINT-V02.md) for the A1–A5 execution flow, archived controls and next experiments.

**Current checkpoint.** I01–I09 now have a runnable path through the [local report](../sim/evidence/2026-12-12/REPORT.md). The decision is to withhold hardware ranking. The diagrams describe dependencies for a fresh implementation or replication. Start by reproducing the current report before changing a model.

This is a work plan for the [console simulator](../sim/README.md). I identifies a software delivery, S a science experiment and M a machine experiment. The [research programme](RESEARCH-PROGRAMME.md) defines the protocols. The [concept gates](GRAPH-PLAN.md) remain separate. A running command establishes software behavior only.

## 1. End-to-end decisions

```mermaid
flowchart TD
    accTitle: From the pilot to a feasibility report
    accDescr: Reproduce the pilot, test scientific and timing assumptions independently, and compare machines only for qualified workloads.
    A["Reproduce the CLI pilot"] --> B{"Controls pass?"}
    B -->|No| C["Repair and rerun the pilot"]
    C --> A
    B -->|Yes| D["Estimate scientific uncertainty"]
    B -->|Yes| E["Calibrate virtual resources"]
    D --> F{"Useful at fixed quality?"}
    E --> G{"Timing error acceptable?"}
    F -->|No| H["Report limits or request a new tracer"]
    G -->|No| J["Revise cost model and reserve new tests"]
    J --> E
    F -->|Yes| K["Match workload, output and budget"]
    G -->|Yes| K
    K --> L["Compare eligible architectures"]
    L --> N["Report feasibility and uncertainty"]
    H --> N
```

Both positive branches must reach the comparison. If either fails, retain the negative result and withhold the ranking. A restricted result can still support a decision to stop. Changing a model after seeing held-out results starts a new study with fresh holdouts.

## 2. Software delivery

```mermaid
flowchart TD
    accTitle: Software delivery dependencies
    accDescr: After the pilot, version the observation pipeline and implement bounded scheduling in parallel. Merge qualified traces and observation workloads for integration.
    I01["I01 · Reproduce baseline"]
    I02["I02 · Version observation files"]
    I03["I03 · Bound queues"]
    I04["I04 · Noisy inference and scoring"]
    I05["I05 · Record and replay work"]
    I06["I06 · Model instrument response"]
    I07["I07 · Calibrate compute costs"]
    I08["I08 · Integrate acquisition and replay"]
    I09["I09 · Publish a local run report"]
    I01 --> I02
    I01 --> I03
    I02 --> I04
    I03 --> I05
    I04 --> I06
    I05 --> I07
    I06 --> I08
    I07 --> I08
    I08 --> I09
```

Arrows give the build order. The table specifies the additional experiment required before accepting each delivery. A failed gate preserves the last reproducible version.

| Delivery | Primary code owner | Acceptance artifact |
|---|---|---|
| I01 · Existing pilot | Cli and tests | Release build, S01 and S02 controls, M01 event ordering and six matching replay times |
| I02 · Versioned | Cli and Core | Separate persistence from command selection. Version observation and estimate files. Test legacy input, missing values, zero and incompatible schemas. |
| I03 · Bounded replay | Machine | M02 bounded read and write queues, occupancy counters and a hand-checked blocked schedule. Preserve unbounded replay. |
| I04 · Synthetic holdout | Simulation and Application | Inject independent noise, emit a probability and score it blind. Deliver the S03 protocol, paired results and shuffled control. |
| I05 · Logical trace | Machine and Application | M03–M05 dependency traces, CPU reference and explicit transfer costs. Reconcile logical operations and recorded bytes. |
| I06 · Detector v2 | Simulation | S04 response operators, residuals and flux tests. Freeze one observation workload with a quality threshold. |
| I07 · CPU only | Machine | M06 host measurements, predictions and held-out residuals. Record which devices qualify. |
| I08 · Virtual storage | Application | M09 replay of the frozen S04 stream with queue limits, failure injection, latency and dropped frames |
| I09 · Reported | Cli and tests | M10 comparison or documented abstention. Include commands, hashes, uncertainty, limitations and the next decision. |

For a negative result, issue an interim report immediately. I09 describes the full integration report. Do not block a CPU-only experiment on optional hardware.

## 3. Scientific evidence

```mermaid
flowchart TD
    accTitle: Scientific controls and branches
    accDescr: Geometry and ambiguity controls precede noisy inference and response modelling. Forecasts, comparisons and archival replay test different claims.
    S01["S01 · Emission geometry"]
    S02["S02 · Identical projections"]
    S03["S03 · Noisy depth probe"]
    S04["S04 · Instrument effects"]
    S05["S05 · Forecast horizons"]
    S06["S06 · Environmental matches"]
    S07["S07 · Archival replay"]
    S01 --> S03
    S02 --> S03
    S03 --> S04
    S04 --> S05
    S04 --> S06
    S04 --> S07
    S05 -.->|Trajectories only| S06
```

S01 and S02 have synthetic controls in the pilot. S03 has one matched synthetic holdout and S04 has development controls. S05–S06 score supplied fixtures. S07 has an archive eligibility decision and synthetic replay only. Solid arrows show the proposed order for this study. S06 can compare matched observations independently of S05. Its trajectory comparison requires S05. S07 needs an approved archive and calibration record. Results from S07 are required before claiming that synthetic findings transfer to real observations.

| Decision | Continue when | Otherwise |
|---|---|---|
| S01 and S02 | Emission epochs match the analytic fixture, ambiguous inputs are identical and inference abstains | Check frame, answer leakage and truth isolation |
| S03 | At noise SD 0.5 the lower 95% bound for paired Brier improvement over 0.25 exceeds zero and the shuffled control shows no significant gain | Retain uncertainty, audit leakage and report the failed endpoint |
| S04 | Frozen flux and residual checks pass for the chosen instrument settings | Isolate the failed response term before integration |
| S05 | A variable beats persistence under the frozen score and coverage rule | End its supported horizon at the first failure |
| S06 | Comparable scales, selection, covariance and rank stability support a match | Withhold the score or report an unstable ranking |
| S07 | Held-out archival tracers support transfer within the declared domain | Restrict conclusions to the tested synthetic domain |

S05 and S06 require approved upstream model and feature contracts. Keep the 1 ly cube separate from the 500 ly radius SOL-500 reference. No study here directly observes a remote present.

## 4. Machine evidence

```mermaid
flowchart TD
    accTitle: Machine calibration and comparison
    accDescr: Validate event ordering, queues, compute and transfer accounting. Calibrate traces before integrating acquisition. Optional architectures feed the final comparison.
    M01["M01 · Ordered events"]
    M02["M02 · Bounded queues"]
    M03["M03 · CPU dependencies"]
    M04["M04 · Offload model"]
    M05["M05 · Trace accounting"]
    M06["M06 · Calibration"]
    M07["M07 · Near-memory option"]
    M08["M08 · Placement option"]
    M09["M09 · Acquisition replay"]
    M10["M10 · Compare at fixed quality"]
    M01 --> M02
    M02 --> M03
    M02 --> M04
    M03 --> M05
    M04 --> M05
    M05 --> M06
    M06 --> M07
    M06 --> M08
    M06 --> M09
    S04["S04 · Frozen workload"] --> M09
    M09 --> M10
    M07 -.-> M10
    M08 -.-> M10
```

M01–M05 have schedule and accounting controls. M06 covers a single CPU kernel. M07–M10 retain model assumptions and withhold hardware rankings. M04 covers transfer accounting in software. A device without measurements stays uncalibrated. Dashed inputs to M10 are optional. A CPU-only run can report a baseline but cannot establish a hardware ranking.

- **M02–M05.** Preserve read, write and completion counts. Reject impossible dependencies, deadlock and overflow. Test serial and concurrent schedules separately.
- **M06.** Fit on sizes 16, 32, 64 and 128. Reserve 48 and 96. Freeze the proposed median absolute percentage error limit of 20% per held-out size before measurement. Investigate ordering reversals beyond repeat variability.
- **M07–M10.** Use the [optional references](DEPENDENCIES.md) for placement assumptions. Include communication, queueing and commit costs. Compare only equivalent outputs under a common budget. Record an inconclusive ordering if uncertainty prevents separation.

## 5. Agent handoff

From the repository root, choose a fresh run directory and retain it for comparison.

```sh
python3 tools/check_docs.py
./sim/verify.sh
./sim/experiment.sh runs/flow-baseline
(cd sim/runs/flow-baseline && sha256sum -c SHA256SUMS)
./sim/research.sh replay runs/flow-report
(cd sim/runs/flow-report && sha256sum --quiet -c SHA256SUMS)
```

For a fresh replication, assign the observation and machine tracks independently after I01. Keep the legacy observation and workload fixtures immutable. Before merging, rerun the baseline and compare outputs excluding environment metadata and its checksum. Record each delivery ID, protocol revision, command, input and output hashes, result, failed checks and next decision. See the [agent brief](../sim/AGENTS.md) for the next checks and the [module boundaries](SIMULATOR-PLAN.md) for dependency rules.
