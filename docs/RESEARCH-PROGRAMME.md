# DFID.Sim research programme

Start with the [roadmap](../ROADMAP.md) for the current milestone and the decisions ahead.

See the [prioritized experiments and evidence](NEXT-RESEARCH.md) for the next measurement decisions.

See the [findings register](../FINDINGS.md) for citable results, limits and supporting reports.

See [the 0.3.0 research report](SPRINT-V03.md) for the B1–B9 execution flow and decisions. See [the v0.2 study](SPRINT-V02.md) for the A1–A5 execution flow, archived controls and next experiments.

Follow the [implementation and research flow](IMPLEMENTATION-FLOW.md) for delivery order, prerequisites and stop decisions.

**Decision to support.** Which observations improve comparisons of galactic environments, how far can their evolution be inferred, and what machine resources would those inferences need at a fixed quality? A useful outcome may be an unidentifiable variable, an inconclusive ranking or a rejected hardware design.

**Starting point.** The [DFID.Sim console module](../sim/README.md) contains a geometry check, a two-case static synthetic instrument, blind inference, scoring and a discrete-event cost model. It includes an [agent brief](../sim/AGENTS.md), reproducible pilot and tests. The concept repository retains the [software design](SIMULATOR-PLAN.md) and [ownership map](DEPENDENCIES.md). The [reviewed run](../sim/evidence/2026-12-12/REPORT.md) covers a synthetic study, a CPU screen and an explicit abstention on hardware ranking. No P03–P11 gate is closed by the pilot.

## v0.5 · Virtual instrument development

The [adaptive observation report](ADAPTIVE-SUMMARY.md) covers the separate scheduling experiments and their limits. Its evidence map separates training, comparator selection and assessment.

**Current question.** How small a change in the mixture of two sources can survive background light, wavelength error and finite exposure? The [first count experiment](SPECTRAL-COUNT-PROTOCOL.md) has an analytical reference and a [Python development fixture](COUNT-DEVELOPMENT.md). All four development counts agreed with predictions. Detection fell short of 80%, and shifting the target alone raised false alarms above 5%. The simulator replication and independent evaluation remain pending.

| Decision | Evidence | Next action |
|---|---|---|
| Can an independent implementation reproduce the experiment? | [F063](COUNT-DEVELOPMENT.md#independent-net-replay) matched the eight development streams and all 40,000 paired decisions. | Check the [sampling contract](COUNT-SAMPLING.md) in the main console before evaluation. |
| Is learning the schedule useful? | The [matched test](FEEDBACK-PILOT.md) found a small benefit from updating the last choice in some settings. Extra background measurement mattered more at unequal fractions. | Retain simple baselines. [Test a measurement of residual background drift](NEXT-RESEARCH.md#next-test-of-background-transfer) before learning when to request it. |
| Is the two-channel measurement sufficient? | [Identical count distributions](TWO-BIN-SHIFT-LIMIT.md) at a known registration bound | Include an unknown answer for ambiguous measurements. Compare more channels with an independent wavelength reference. |
| What should the bench measure first? | [Exposure and calibration forecasts](SPECTRAL-FORECASTS.md), [read-noise sensitivity](REGISTRATION-READOUT.md) | Measure background transfer, drift, usable rates, spectral coverage and covariance before ranking hardware. |

Use the [console handoff](VIRTUAL-INSTRUMENT-PLAN.md#console-handoff-and-evidence) for implementation order. A successful replication is evidence about the software. Physical validation and astronomical comparisons require their own evidence.

## v0.4 · Information recovery

The [preview 2 synthesis](V04-RESULTS.md) links all eight pilot reports. Each pilot uses a frozen protocol, evaluation cases and a decision rule.

| Study | Question | Status |
|---|---|---|
| C1 | Does a larger output grid help when detector readings stay fixed? | Pilot complete |
| C2 | How many binary profiles yield identical layer means? | Pilot complete |
| C3 | Do gains survive measurement noise under fixed exposure? | [Pilot complete](NOISE-RESULTS.md) |
| C4 | What changes when partial observations share errors? | [Pilot complete](OVERLAP-RESULTS.md) |
| C5 | Are uncertainty intervals calibrated by scene and density? | [Pilot complete](STRATIFIED-COVERAGE-RESULTS.md) |
| C6 | How does uncertainty grow when predicting a reference epoch? | [Pilot complete](EPOCH-UNCERTAINTY-RESULTS.md) |
| C7 | Which measurements offer the largest gain per unit cost? | [Pilot complete](COST-FRONTIER-RESULTS.md) |
| C8 | Do results transfer to unseen scene families? | [Pilot complete](SCENE-TRANSFER-RESULTS.md) |

## Evidence and experiment design

Maintain two separate records per run. One records what can be learned about the scene. The other records the resources required for that workload. A correct timing estimate cannot establish scientific validity. Faster execution of a biased reconstruction confers no scientific advantage.

1. Before running a study, freeze the question, target population, comparison scale, observation operator, input hashes, parameter grid, excluded cases, scoring rule, decision threshold and resource budget. Version every change. Keep exploratory runs separate.
2. Split by independent scene or sky region before tuning. Hold out complete histories, including all their projections. Share random seeds across paired methods. Reserve a second generator with different geometry, discretization and nuisance parameters. Only the evaluator can read the hidden truth. Remove truth-bearing filenames and metadata from inputs.
3. Save native RAW and calibrated OBS separately when real acquisition is introduced. Record instrument response, calibration IDs, units, masks, covariance and provenance. Distinguish past-light-cone constraints LC, reference distributions REF, histories HIST, forecasts FORE and derived features FP. Field status is independent of epoch. Preserve unknowns and measured zeroes.
4. Save the code revision or archive digest, runtime, host, model versions, commands, seeds, profile and full results including failures. Hash artifacts. Report sample sizes, exclusions, abstention rate and conditional errors together. Use paired scene-level intervals, grouping shared observations. Never count pixels as independent experiments.
5. Freeze the evaluation set until the pipeline passes synthetic controls. Repeat with independent seeds and alternate assumptions. Publish failed replications. A change to the test set creates a new study.

## Science work packages

| ID | Question and control | Deliverable and decision |
|---|---|---|
| S01 | Does static geometry preserve emission times under a reference-epoch change? Vary side, reception and distance. | Compare analytic face centres and angle with independent calculations. Reject frame ambiguity, nonphysical input or answer leakage. |
| S02 | Can the image distinguish equal columns at different depths? Pair near and far sheets at identical brightness. | Require identical noiseless images and abstention for every ambiguous pair. An ideal foreground probe is a positive control. Any leak stops the study. |
| S03 | Does a noisy distance constraint improve depth inference? Compare image alone, image plus probe and shuffled probe. | Save probabilities, Brier scores, coverage, abstentions and paired intervals under the protocol below. Restrict conclusions to simulated conditions. |
| S04 | Which effects survive realistic acquisition? Add one of PSF, sampling, Poisson counts, read noise, missing channels or calibration drift per ablation, then combine. | Check flux accounting, empirical noise variance and residuals. Use competing geometries and independent tracers. Retain multiple admissible depths when unresolved. |
| S05 | How long is a forecast informative for each variable? Compare persistence, a simple baseline and approved upstream transitions. | Withhold epochs, test conservation and uncertainty coverage. Report error and proper score by horizon. End the supported interval at the first failed horizon. Leave unsupported horizons unknown. |
| S06 | Can environmental analogues be recovered? Use matched supports, planted analogues, unrelated decoys and shuffled labels. | Report top-k recall, false matches and rank stability under missingness, shared calibration, selection and prior changes. Compare OBS, REF and trajectories separately. Abstain without compatible features and covariance. |
| S07 | Do synthetic findings survive archival replay? Audit an upstream-approved dataset such as NGC 628 before import. | Pin license, version, calibration and shared data lineage. Compare withheld tracers and documented baselines. Suspend transfer claims on domain shift or missing provenance. |

Use the [time contract](TEMPORAL-RECONSTRUCTION.md) for coupled evolution and [feature contract](FINGERPRINTS.md) for comparisons. The fictional 1 ly cube at 1000 ly tests geometry. The GERG SOL-500 reference has radius 500 ly. Never rank one against the other. Hindcasts cannot directly validate a remote present.

### Frozen study S03

Use a balanced two-sheet population. Normalize the ideal near-plane sum by total column brightness. Let the observed probe be that fraction plus zero-mean Gaussian noise of known standard deviation in {0.1, 0.5, 1, 2}. Keep the image exact initially. Use equal prior odds and the two Gaussian likelihoods. Treat the absent probe separately with probability 0.5 and UNKNOWN depth. Compute the probability of near with a stable logistic function of (probe − 0.5) / variance. No thresholded depth is required for scoring.

Proposed pilot design uses sides 8, 32 and 64, seeds 0–99 for development and 100–299 for held-out pairs, fresh noise per sheet and a separate recorded permutation seed. Pair bootstrap by seed across sizes using 2000 resamples. Primary endpoint is mean Brier improvement over 0.25 at standard deviation 0.5, averaged over sizes within seed. Require the lower percentile bound of a two-sided 95% interval above zero and no significant improvement for the shuffled negative control. Treat other noise levels as exploratory. Revisit sample size using development variance before freezing the study. The [S03 review](S03.md) retained the planned sample size. The original held-out set is now historical evidence.

## Machine work packages

Keep physical coordinate years, virtual machine nanoseconds and host elapsed time separate. Functional CPU work supplies a trace. Analytical serial accounting and event replay consume the same trace. Hybrid studies must validate trace completeness before making predictions.

| ID | Experiment | Acceptance evidence |
|---|---|---|
| M01 | Deterministic virtual clock and simultaneous events | Stable time and sequence order, no reversal, checked overflow and repeatable output |
| M02 | Shared read/write link, then bounded buffering, banks and contention | Exact hand schedules, byte conservation, backpressure and queue saturation tests |
| M03 | CPU lanes, then dependency chains and cache sensitivity | Single-lane reference, independent tasks, no execution before dependency completion |
| M04 | Accelerator offload with separate host link, device memory and launch costs | Compare resident and streamed inputs, include upload and return traffic, verify output against CPU |
| M05 | Record and replay batches from projection and reconstruction | Check counts against instrumented kernels. Distinguish logical bytes, cache traffic and device transfers. |
| M06 | Calibrate CPU first, then available GPU | Fit independent microbenchmarks, predict withheld sizes, report residuals and uncertainty per resource |
| M07 | Optional NOVA-X near-memory placement | Charge bank conflicts, movement, metadata, coherence and commits. Compare optimized incremental CPU/GPU at equal quality. |
| M08 | Optional MOSAIC scheduling | Compare fixed and adaptive placement on the same dependency traces including communication overhead |
| M09 | Integrate acquisition, computation and storage | Bound queues, measure dropped frames and completion latency under bursts and failure injection |
| M10 | Sweep architectures with frozen scientific outputs | Publish latency, memory, cost and uncertainty. Report energy only with calibrated evidence. Retain dominated designs and failure reasons. |

The [bounded replay](MACHINE.md) handles M01–M05. [M06](M06.md) records one measured sequential CPU kernel. [M07 and M08](PLACEMENT.md) are cost explorations. M09 and M10 cover synthetic acquisition and a decision to withhold a ranking. QPU experiments remain conditional on a measured classical bottleneck and must include preparation, transfer, sampling and decoding. Quantum optical links are a separate instrument study.

### Calibration protocol M06

Start with sizes 16, 32, 64 and 128. Hold back 48 and 96. Use Release builds, document CPU affinity, runtime, power policy and warmup. Time the projection kernel separately from allocation, generation, serialization and process startup. Record at least 30 timed repetitions per size after warmup and peak resident memory. Fit transfer and compute rates on separate kernels. Check the actual execution schedule against replay before fitting. The pilot CPU loop is sequential.

Proposed screening rule requires median absolute percentage error at most 20% on each withheld size and no unexplained ordering reversal beyond repeat variability. Freeze the rule before measuring. If it fails, localize residuals by stage, add the missing resource and reserve new holdouts. Do not rank hypothetical devices from uncalibrated profile times.

## Handoff and dependencies

Run S01 and S02 controls before S03. S04 precedes S07. S05 and S06 require approved model and data contracts. M01–M05 precede M06, which precedes architecture comparisons. M09 combines S04 and calibrated traces. M10 requires a fixed scientific workload and explicit quality criteria.

Deliver each work package with a runnable command, immutable inputs, tests, machine-readable results, a short interpretation and a list of unresolved questions. Record software status separately from evidence status. Follow the [decision graph](GRAPH-PLAN.md) before extending physical research or touching upstream code.
