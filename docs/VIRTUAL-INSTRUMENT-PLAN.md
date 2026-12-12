# Virtual Instrument Laboratory · proposed v0.5

The first experiment asks whether two projected emission mixtures can be distinguished at a fixed elapsed time when the wavelength scale, background and detector response are uncertain. The initial result should be a curve of detectable contrast against exposure for each instrument setting. Use the same target, sky support and error criteria across settings.

The [seven research questions](NEXT-RESEARCH.md) contain the literature and pinned submodule readings. The [findings register](../FINDINGS.md) contains the results available today. This document specifies a future console study. Implementation, physical acquisitions and archive ingestion each require a separate scope decision.

## Starting point and dependencies

| Available evidence | What it establishes | Next dependency |
|---|---|---|
| [C1–C8](V04-RESULTS.md) and [S04](INSTRUMENT.md) | Synthetic spatial and detector controls with known truth | Reproduce the baseline and preserve its units and seeds for regression |
| [F019 and F020](NEXT-RESEARCH.md) | An aggregation counterexample and four Python count checks | Independent .NET replay and additional held-out cases |
| [F051–F053 development controls](COUNT-DEVELOPMENT.md) | Stream failures, a frozen sampling contract and 40000 paired trial records | Exact per-stream comparison before evaluation |
| [F054 ambiguity](TWO-BIN-SHIFT-LIMIT.md), [F055–F056 costs](REGISTRATION-CHOICE.md) and [F057 read noise](REGISTRATION-READOUT.md) | A two-bin ambiguity, calibration costs and readout sensitivity | Measure detector coverage, transfer and read covariance |
| [Paired spectral forecast](SPECTRAL-PAIR-FORECAST.md) and [readout analysis](SPECTRAL-READOUT-INFORMATION.md) | Conditional predictions for specified instruments | Joint tests with stochastic counts and real response curves |
| [Bench protocol](SPECTRAL-BENCH-PROTOCOL.md) | Acquisition schedule and decision rules | Equipment selection, calibration and new sessions |
| [Archive audit](ARCHIVE.md) | M31 eligibility blockers | Verified permissions, calibration and independent evaluation lineage |
| [Host timing](HOST-TILING.md) | One host and a specified projection loop | Representative workload at fixed scientific accuracy |

## Research flow

```mermaid
flowchart TD
    accTitle: From a known mixture to an instrument decision
    accDescr: Analytical controls precede synthetic runs. Independent calibration and archive eligibility precede transfer. Profiling follows an accepted workload.
    A[Define flux and support] --> B[Check aggregation and depth ambiguity]
    B --> C[Replay the four count controls]
    C --> D[Run fixed-time synthetic observations]
    D --> E[Freeze acquisition and inference]
    E --> F[Evaluate independent bench sessions]
    F --> G{Power and false alarms supported?}
    G -->|Revise| D
    G -->|Yes| H[Evaluate held-out astronomical observations]
    I[Audit data and lineage] --> H
    H --> J[Profile qualified workloads]
```

Before drawing an intrinsic contrast curve, check whether the selected readout can separate the [two indistinguishable scenes](SOURCE-CONTRAST-BOUNDS.md#an-exact-ambiguity-from-background-dilution). For their shared two-bin probabilities, report intrinsic ordering as unknown. Keep observed spectral differences separately. For any calibrated alternative, include [blank acquisition](BLANK-TRANSFER.md#what-the-exact-blank-distribution-saves) in elapsed time, count abstentions as missed detections and state the range of backgrounds covered. Leave unsupported points on the curve unfilled. These checks follow the frozen count replication.

For unknown source mixtures, use the [four-bin recovery calculation](INTRINSIC-RECOVERY.md) as a conservative reference. It separates the general false-alarm guarantee from power at two specified alternatives. Keep unknown outcomes in the denominator.

Record failed controls and any inconclusive decisions. After revision, reserve new independent evaluation data. Metadata review can run alongside synthetic work. Keep the [mixed-depth pilot](DEPTH-CHANNEL-PILOT-PLAN.md) as a separate test of a hypothetical response operator. An observed spectral channel has wavelength support. A distance assignment needs additional evidence.

## Seven work packages

### 1. Fix the estimand and sample

Use two source components A and B on common sky apertures. Define signed contrast as (B−A)/(B+A) from background-corrected source fluxes. The primary estimand is target contrast minus reference contrast for the integrated light. Store a separate region-weighted comparison. At zero source flux mark the ratio unknown. At low signal carry uncertainty through the denominator and report abstentions. Save mask, spatial scale, wavelength window, component convention and weights.

Reproduce F019 with (flux, contrast) pairs (9, 0.2) and (1, −0.6). Require +0.12 for integrated light and −0.20 for the mean region. Repeat with an omitted faint region and flag the changed support. Deliver a table with one row per weighting and mask.

### 2. Establish observable directions

Exchange the order of two optically thin emitters with the same apparent profiles. Require equal noiseless spectra and unknown depth ordering. Compare two bins, 16 bins and a full spectral reference at separations of one and two observed line standard deviations. Fit contrast and shift together. Record singular values, scale choices, noise covariance and finite perturbations near the null directions. A depth preference on the identical pair requires a review for truth leakage. See [F009–F013](../FINDINGS.md).

### 3. Build the virtual measurement in small steps

| Delivery | Inputs and operation | Acceptance evidence |
|---|---|---|
| Photon budget | Incident spectral photon rate density × collecting area × exposure × wavelength width × throughput × quantum efficiency. Include solid angle for surface brightness. | A known monochromatic input recovers the predicted mean electrons. Count each efficiency once. |
| Spectral response | Integrate line templates over bin edges after optical blur and wavelength shift. Account for lost photons outside the band. | Bin probabilities plus losses sum to one per source. Reproduce the F020 probabilities. |
| Detector | Add expected sky and dark signal, sample counts, apply electronic coupling, noise, conversion gain, clipping and masks. | Reproduce limiting cases for zero signal, ideal readout, saturation and unavailable data. Preserve uncertainty when summing pixels. |
| Acquisition | Charge elapsed exposure, readout, switching, blank and calibration time. Log simultaneous versus sequential captures. | Compare equal elapsed budgets. Reproduce the fixed-time analytical reference before adding new effects. |
| Monte Carlo | Use independent scene, detector and calibration random streams. Pair competing modes on the same scenes. | Publish per-cell trials, detection counts, false alarms, interval coverage, bias, RMSE and availability. |
| Reporting | Export the input parameters, model revision, random stream identifiers, results and checksums to a fresh run directory. | Regenerate every summary from archived rows and disclose omitted or invalid comparisons. |

First run the [four F020 controls](NEXT-RESEARCH.md#independent-count-check). Use 1600 detections per aperture, a source probability of one half per event, D = 2 and a rejection threshold of 48. For 10,000 independent trials per condition the simultaneous prediction ranges are 403–530 aligned null alarms, 7562–7817 detections at contrast 0.25, 1489–1710 alarms with target-only shift and 402–530 with shared shift. Both shifts are +0.1 observed line SD. Freeze seeds before sampling. Investigate an excursion using the saved run and distribution before changing a rule.

For the next control use Poisson totals, simultaneous apertures, symmetric known background, negligible read noise and target drift bounded by 0.025 line SD. The exact one-second grid crosses 80% power at 1352 s for D = 1 and 10 events/s per aperture, and 1160 s for D = 2 and 2 events/s. These are analytical benchmarks. Evaluate empirical rates with uncertainty at the declared times. [Fixed-time derivation](SPECTRAL-PAIR-FORECAST.md#forecast-for-a-fixed-exposure-with-random-photon-totals)

### 4. Measure instrument response

Start with the [758-frame diagnostic](SPECTRAL-BENCH-PROTOCOL.md#first-runnable-pilot). The first session has 662 frames and the second has 96. Add the F016 unequal-background control as a separately counted block. Estimate the gain curve, read covariance, dark signal, line profiles, drift and usable event rates. Predict the second session with the frozen first-session calibration.

| Candidate | Measurement to request or perform | Decision |
|---|---|---|
| Monochrome CMOS with linear raw output | Dark and flat pairs, saturation and manual exposure control | Baseline if raw signal and settings are reproducible |
| Scientific CMOS | Per-pixel gain and read variance, row and column covariance, exposure timing | Compare on the same aperture, elapsed time and calibrated flux |
| Photon-counting SPAD | Dark counts, timing resolution, dead time, afterpulsing and count-rate linearity | Evaluate a separate event likelihood if timing is relevant to the target |

Use the [detector measurement references](INSTRUMENT-INFORMATION.md). A physical read mode can change the number of amplifier reads. Digital binning uses the already recorded samples. Preserve both acquisition metadata and raw samples.

### 5. Confirm the selected configuration

Choose one condition on development data and register its decision rule before validation. Require an upper confidence bound at most 5% on false alarms and a lower bound at least 80% on power for the stated contrast. Use one-sided 97.5% bounds for simultaneous 95% coverage across these two claims. Inspect coverage by count level and report abstentions. Recalculate sample size for session dependence or multiple claims. The [312 trials per class example](SPECTRAL-BENCH-PROTOCOL.md#planning-the-number-of-independent-trials) assumes independent comparisons and true rates of 2% and 90%.

### 6. Evaluate astronomical transfer

Screen PHANGS–MUSE first for matched region masks, repeated observations and independent backgrounds. Assess Gaia separately for local distance constraints and PHANGS–ALMA for complementary molecular emission. Keep LGLBS under its existing S07 decision. For each candidate record permission, product version, checksum, unit conversion, response, footprint and overlap between training and evaluation inputs. With eligible data, inject known mixtures, hold out whole galaxies and compare against total-flux and shuffled controls. Report recovery by observable and support. Keep the [light-cone and reference-epoch fields](TEMPORAL-RECONSTRUCTION.md) distinct.

### 7. Profile the qualified workload

Use CPU as the reproducible baseline and compare GPU with equivalent error tolerances, fixed inputs and transfers included. Measure wall time by stage, working memory, data movement and dispersion across repeats. Evaluate FPGA streaming, near-memory processing or other accelerators only against a demonstrated bottleneck. Report energy only with measurement scope and units. Keep QPU proposals distinct from any quantum optical link. [Compute scope](COMPUTE.md)

## Console handoff and evidence

Use the existing C# projects. Core owns units, observation contracts and unknown states. Simulation owns synthetic truth and response sampling. Application coordinates experiments, inference and scoring. Machine accounts for resource scenarios. Cli parses options and writes reports. Give inference the measurements, response, calibration and permitted metadata. Restrict truth access to generation and evaluation. Keep the pinned repositories optional. [Existing project layout](../sim/README.md) · [Upstream contracts](UPSTREAM-CONTRACTS.md)

### First implementation milestone

The following work is proposed for a separate implementation decision. Keep the scope to the four fixed-count cells. Leave photon arrival timing, hardware simulation and camera acquisition for later decisions.

| Order | Responsibility | Review check |
|---|---|---|
| 1 | Core defines the count inputs, support identity and explicit unknown state. | Aggregation gives +0.12 and −0.20 for the [two weighting rules](SPECTRAL-COUNT-PROTOCOL.md#question-and-controls). Zero flux stays unknown. A missing region changes support. |
| 2 | Simulation maps a development label, trial and event to the [specified stream word](COUNT-SAMPLING.md#stream-and-event-layout). | Reproduce the first block and complete record digest of each of the eight streams. Changing batch boundaries and traversal order must preserve the records. |
| 3 | Application compares signed right counts using only paired observations. | Reproduce all 40000 [development decisions](COUNT-DEVELOPMENT.md#decision-boundary-check). Check −48, 47, 48 and 49 individually. Exclude source labels, seeds and generated truth from inference. |
| 4 | Cli records the run parameters, runtime, rows, summaries and checksums. | Retally from archived rows. Refuse missing or duplicate keys, mismatched totals, illegal counts and a changed tally. Preserve failed runs. |
| 5 | A reviewer compares the sampling implementation and protocol with the independent fixture. | Open reserved evaluation streams only after review. Use prediction intervals on fresh draws. Never require the development hit counts on new streams. |

The Machine project has no new responsibility in this milestone. Keep the measured result invariant under machine policy. If the software succeeds while reproducing excessive false alarms, report both outcomes. The [uncertainty check](COUNT-DEVELOPMENT.md#what-the-rates-support) illustrates the distinction.

**Verification checkpoint.** In a clean checkout at 9a26269 without optional submodules, the F030–F053 reproduction commands matched the archived results. The combined verification process received SIGTERM during the simulator suite. Running the suite again separately completed through C8. The remaining [simulator workflow](../.github/workflows/simulator.yml) commands, research checksums and optional strict historical plane hashes passed on Linux with .NET SDK 10.0.405 and runtime 10.0.16. Some scientific controls intentionally report negative decisions. The evaluation labels remain unopened.

### Existing checks

From the repository root, reproduce existing evidence with the following commands. The first two check documentation and reference mappings. The remaining commands exercise existing simulator controls.

```sh
python3 tools/check_docs.py
python3 tools/check_references.py
./sim/verify.sh
python3 tools/check_depth_channel_design.py --simulate --cli ./sim/dfid
python3 tools/check_fingerprint_covariance.py
```

To reproduce the published Python count control alone, run the following from the root with NumPy and SciPy available.

```sh
sed -n '/^\x60\x60\x60python$/,/^\x60\x60\x60$/p' docs/NEXT-RESEARCH.md | sed '1d;$d' | python3
```

The [forecast replay](SPECTRAL-FORECASTS.md#reproduce-f030f050) reads a pinned Git revision. Use a checkout containing that history. The [development replay](COUNT-DEVELOPMENT.md#full-reproduction) uses only the files in the current checkout and has a separate [quick retally](COUNT-DEVELOPMENT.md#evidence-and-quick-retally).

For each study deliver a frozen protocol, raw or synthetic input identifiers, calibration and truth lineage, observation rows, a decision table and reproduction instructions. Link the report from [FINDINGS.md](../FINDINGS.md) using the next free ID. Preserve negative results and cite the exact revision in any publication.
