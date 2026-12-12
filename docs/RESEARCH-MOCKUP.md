# DFID research mockup

For the interactive assembly, [start DFID Studio](../studio/README.md). Its **3D model** follows the illustrated optical head, acquisition hardware and external compute station. **System graph** shows where reconstruction, evolution and comparison enter the data flow. The [component index](../studio/COVERAGE.md) connects the two views to the research records.

![Exploded isometric mockup of the observation, reconstruction, evolution and comparison modules on a shared compute base, with two optional research branches](figures/dfid-research-mockup.svg)

The mockup shows a conceptual observatory for comparing galactic environments and their inferred evolution. The vertical arrangement follows the data products from received light to comparable fingerprints. Compute and storage support all four science layers. The illustrated parts group functions and carry no physical dimensions or performance estimates.

| Module | Subassemblies | Research and evidence |
|---|---|---|
| Observation · RAW / OBS | Aperture and foreoptics, spatial sampling, spectrograph, detector, guide/context arm and calibration reference | S04 has synthetic detector controls for blur, sampling, count noise, read noise, missing channels and gain drift. See the [instrument concept](ARCHITECTURE.md) and [control results](INSTRUMENT.md). |
| Light-cone reconstruction · LC | Complementary tracers, depth likelihood and voxel-level evidence | S03 tests whether a noisy distance constraint improves inference on synthetic sheets. The later [depth-channel design](DEPTH-CHANNEL-DESIGN.md) explores measurement placement. See the [S03 study](S03.md). |
| Temporal evolution · REF / HIST / FORE | Time-indexed state, coupled evolution models, history smoothing and forecast ensembles | S05 asks for variable-specific forecast horizons against a persistence baseline. REF is model-evolved, HIST is retrodicted and FORE is forecast. See the [temporal contract](TEMPORAL-RECONSTRUCTION.md) and [epoch-uncertainty results](EPOCH-UNCERTAINTY-RESULTS.md). |
| Fingerprint comparison · FP | Matched spatial support and epoch, feature extraction, covariance and analogue ranking | S06 defines controls for recovery and ranking stability. GERG SOL-500 supplies the reference context. See the [fingerprint contract](FINGERPRINTS.md) and [research programme](RESEARCH-PROGRAMME.md). |
| Compute and storage | CPU/GPU reference, host/device memory, evidence storage and scheduling | M06 records a measured sequential CPU kernel. M07 and M08 explore near-memory placement and scheduling costs. QPU trials are conditional on classical profiling. See [CPU calibration](M06.md), [placement](PLACEMENT.md) and [compute](COMPUTE.md). |
| Quantum optical link | Coherent optical link, timing, memories and loss accounting | Optional instrument study with a separate comparison against classical acquisition. See the [observatory design](ARCHITECTURE.md). |

For a worked example, open the detector in Studio and [compare the C3 sampling grids](../studio/COVERAGE.md#read-the-detector-panel). To explore when a scheduler should repeat a background measurement, use the [separate console examples](../tools/AdaptivePilot/README.md#watch-one-session). Studio does not execute the scheduling experiment.

The project names identify sources for methods and interfaces. The [portfolio map](DEPENDENCIES.md) records ownership and evidence boundaries. The [decision graph](GRAPH-PLAN.md) tracks required and optional gates.
