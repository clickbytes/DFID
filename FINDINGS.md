# DFID findings

Use the stable ID and the linked source together when compiling a report. Preserve the evidence type, assumptions and limits with each claim. The initial register covers the main A–C study decisions, the spectral studies and selected controls through [ad2e9c8](https://github.com/clickbytes/DFID/tree/ad2e9c8). The linked reports contain the full parameter grids and reproduction procedures.

## Highlights

- **F010 · Calibration can dominate photon count.** Under the same differential wavelength error, quadrupling detections raised false alarms from 16% to 39%.
- **F013 · The preferred physical readout changes with flux.** Four channels led at low counts and 32 at high counts in one read-noise scenario.
- **F016 · A balanced control can miss a background error.** Include a pair with equal nonzero source contrast and unequal backgrounds.
- **F009 · Distance needs independent evidence.** Two different emitter orders can produce identical spectra.

## Reconstruction and comparison

| ID | Evidence | Finding and scope | Source |
|---|---|---|---|
| F001 | Simulation | Four ideal depth averages improved reconstruction at equal noise per reading. Equalizing total precision reversed the improvement. | [A series](docs/SPRINT-V02.md) |
| F002 | Simulation | A sparse prior often reduced voxel error while giving unreliable uncertainty estimates. Keep the uniform baseline for comparison. | [B series](docs/SPRINT-V03.md) |
| F003 | Synthetic control | Finer output grids preserved error at fixed data. Four depth means still admitted about 2.74 × 10¹⁶ binary profiles per ray at 64 cells and half occupancy. | [C1–C2](docs/SPRINT-V04.md) |
| F004 | Simulation | At fixed field budget 64² had higher error than 16² across tested positive noise levels. The C7 choice of 16² and four averages transferred in four of six C8 cases. Transverse bands favoured 64² and one column. | [C3 and C7–C8](docs/V04-RESULTS.md) |
| F005 | Simulation | Shared calibration narrowed a difference interval. Under known independent Gaussian noise, measurement sets passed all 30 supported cells while both posterior methods undercovered near zero. | [C4–C5](docs/V04-RESULTS.md) |
| F006 | Simulation | Omitting evolution variance reduced synthetic tracer coverage to 17.04% at the 1000-year horizon. | [C6](docs/EPOCH-UNCERTAINTY-RESULTS.md) |
| F007 | Synthetic control | Cross-covariance assumptions changed the OBS fingerprint ranking. Singular covariance made the overall result unknown. | [Fingerprint controls](docs/FINGERPRINT-EVIDENCE-PLAN.md) |
| F008 | Archive audit | The M31 candidate failed eligibility review. Permission, calibration and tracer lineage remain unresolved. Real-data transfer remains open. | [S07](docs/ARCHIVE.md) |
| F009 | Identifiability | Swapping optically thin emitters at fixed apparent fluxes and line profiles preserves the spectrum. In the ideal four-layer model full mixing also removes all three depth contrasts. | [Projection](docs/INSTRUMENT-INFORMATION.md#what-would-supply-depth-evidence) and [mixing](docs/DEPTH-CHANNEL-DESIGN.md) |

## Spectral instrument

These forecasts compare projected emission components. D denotes line separation in observed line standard deviations. The paired screening target is 80% detection power at a one-sided false-alarm rate of at most 5%. The held-out bench measurements remain pending.

| ID | Evidence | Finding and scope | Source |
|---|---|---|---|
| F010 | Exact count model | At D = 2 and target-only shift +0.1 line SD, false alarms rose from 4.65% to 15.98% at 1600 detections per aperture and reached 38.82% at 6400. Shared shifts largely cancelled under the matched null. | [Drift](docs/SPECTRAL-PAIR-FORECAST.md#model-and-test) |
| F011 | Exact count model | With 6400 detections per region and contrast 0.25, the tolerable target shift was 0.0054 line SD at D = 1 and 0.0845 at D = 2 for an aligned reference. | [Calibration](docs/SPECTRAL-PAIR-FORECAST.md#calibration-target-for-80-power) |
| F012 | Local Fisher information | Two bins lose contrast identifiability with a freely fitted shift. Continuous readout retained 1.94% of known-shift information at D = 1 and 31.51% at D = 2. Sixteen ideal channels retained over 93% of the fitted-shift information at D = 1, 2 and 4. | [Spectral shape](docs/SPECTRAL-READOUT-INFORMATION.md) |
| F013 | Noise model | At D = 2 and independent 3 e⁻ RMS reads, four physical channels retained 74% versus 61% for 32 channels at 400 expected electrons. At 6400 the Gaussian approximation gave 80% versus 94%. Digital grouping retains the original read noise. | [Readout](docs/SPECTRAL-READOUT-INFORMATION.md#when-more-channels-incur-more-read-noise) |
| F014 | Exposure model | At D = 2 and 1 source e⁻/s, increasing symmetric background from 1 to 2 e⁻/s moved the required exposure from 1160 to 1738 s, crossing the 1352 s reference. | [Background](docs/SPECTRAL-PAIR-FORECAST.md#background-can-reverse-the-preferred-design) |
| F015 | Approximation | With four independent blanks, 1% leakage, residual differential bias bounded at 0.0005 e⁻/s and 20 s overhead together raised elapsed time from 1297 to 1390 s. | [Joint budget](docs/SPECTRAL-PAIR-FORECAST.md#joint-operating-budget) |
| F016 | Exact count model | At equal intrinsic contrast 0.25 and D = 2, changing one source fraction from 0.5 to 0.6 raised false alarms from 4.9% to 24.5% at 6400 counts per region. A zero-contrast pair misses this effect. | [Dilution](docs/SPECTRAL-PAIR-FORECAST.md#background-dilution-can-mimic-a-contrast-difference) |
| F017 | Approximation | For 1200 s the optimal sequential blank share rose from 12.2% for dilution alone to 40.8% with spectral asymmetry correction. Predicted power fell from 88.1% to 60.2%. | [Time allocation](docs/SPECTRAL-PAIR-FORECAST.md#split-a-fixed-elapsed-budget-between-science-and-blank) |
| F018 | Design calculation | The 2% false-alarm and 90% power scenario required 312 independent trials per class. With 13 trials per session and assumed correlation 0.10 the model required 650 per class. | [Validation](docs/SPECTRAL-BENCH-PROTOCOL.md#sensitivity-to-shared-session-conditions) |
| F019 | Analytical control | For two regions with fluxes 9 and 1 and contrasts +0.2 and −0.6, integrated contrast is +0.12 while mean regional contrast is −0.20. The weighting changes the sign relative to zero. | [Aggregation](docs/NEXT-RESEARCH.md#1-define-the-quantity-being-compared) |
| F020 | Monte Carlo control | All four 10,000-pair spectral cells fell inside simultaneous 99% prediction bounds. Target-only drift gave 1638 false alarms versus 456 when aligned. | [Count check](docs/NEXT-RESEARCH.md#independent-count-check) |

## Recording and reuse

Append a row for each new material result, including null results, failed controls and reversals. Allocate the next unused F number. Keep old IDs stable. For corrections, link the superseding entry from the original row. Include the evidence type, conditions, outcome, limitation and a relative link to the reproducible report or archived run. Cite the register revision when exporting a document. Keep experimental proposals in the [research programme](docs/RESEARCH-PROGRAMME.md) or [bench protocol](docs/SPECTRAL-BENCH-PROTOCOL.md) until results exist.
