# DFID research priorities

See the [proposed v0.5 console study](VIRTUAL-INSTRUMENT-PLAN.md) for the execution order, reference cases and acceptance criteria.

Start with a software comparison of two projected emission mixtures. The first decision is whether an instrument can distinguish a change in relative source contributions from changes in calibration, background and region selection. The [adaptive pilot](ADAPTIVE-OBSERVATION.md) now has synthetic results. The [next test](#next-test-of-background-transfer) concerns residual background changes. Existing evidence is indexed in the [findings register](../FINDINGS.md). The [reference inventory](UPSTREAM-CONTRACTS.md) records optional readings. The links below pin the specific upstream revisions.

The [spectral forecast guide](SPECTRAL-FORECASTS.md) links the count and calibration studies, including negative controls and a replay at a fixed revision.

## Next decision after the count replay

**Which observation most improves the chance of choosing the closer candidate within one hour?** The [development replay](COUNT-DEVELOPMENT.md) checks sampling. [F059–F061](SPECTRAL-RANK-CONTROL.md) connect count ambiguity, calibration and ranking. Correct software can encounter an impossible choice, and a detector that distinguishes the candidates can still rank them incorrectly if the assumed source shares are wrong.

For main simulator work follow the [console handoff](VIRTUAL-INSTRUMENT-PLAN.md#first-implementation-milestone). Keep the original four cells and the 0.25 detection target unchanged. A separate [standalone study](ADAPTIVE-PILOT.md) tested the four-band ranking and allocation questions below. A matched comparison with a calibrated two-bin design remains open.

| Question | Comparison | Decision |
|---|---|---|
| Can the measurements support a ranking? | Repeat the [swapped pair and tie](SPECTRAL-RANK-CONTROL.md#when-the-correct-winner-changes-but-the-data-do-not) on the same simulated wavelengths grouped into two and four bands. Include perfect registration as a diagnostic. | Stop intrinsic ranking on indistinguishable inputs. Preserve the observed fractions and an unknown rank. |
| Is the bottleneck background calibration or exposure allocation? | Hold the four bands fixed. Compare exact shares, deliberately incorrect shares and estimates from independent blank exposures. For each, compare equal science time with more time on the background-dominated path. | If only exact shares work, improve the background measurement. If both allocations work within uncertainty, retain the simpler equal split. |
| Does the preferred design transfer? | Repeat on independent sessions with the candidates exchanged between paths, a true tie and a second background shape. Then compare a calibrated two-bin design with the four-band design at matched elapsed cost. | If the winner follows the detector position, revisit calibration. If the ordering changes with read covariance or throughput, measure those quantities before selecting a camera. |

**Suggested first budget.** Use the [F045 timing convention](SCIENCE-BLANK-TIME.md#exploratory-protocol) with 3,600 s, four sequential exposures and 5 s overhead each. Reserve 30% of the 3,580 live seconds for two equal blanks of 537 s each. Compare science times of 1,253 + 1,253 s with 626.5 + 1,879.5 s. This isolates allocation on one four-band instrument. Use the same science rate of 100 events/s per path as an illustration. The F061 shares imply blank rates of 25 and 75 events/s if background light transfers unchanged. Take the scheduled blanks first. Under the equal-rate assumption, give the longer science exposure to the path with the higher measured blank rate. Split equally if tied. Freeze the allocation before observing the candidates and propagate the uncertainty from using the same blanks for this choice and the source correction. Include any extra exposure and switching costs within the same hour. The free-calibration cases are diagnostic only. This is a new scenario, so the F045 performance figures do not transfer.

**Proposed ranking screen.** Use the known zero template and contrast gap of 0.125 from F059. Freeze the rule before examining new trials. Require simultaneous 95% confidence bounds supporting ≥80% correct and ≤5% wrong on each ordering, plus ≤5% chance of naming any winner on ties. Count unknowns as missed decisions when scoring correct choices. Report wrong selections and unknowns separately for every setting. Group shared calibration by session. If the screen passes, test an uncertain reference and [shared feature covariance](FINGERPRINT-EVIDENCE-PLAN.md#sensitivity-to-shared-calibration) before extending to multiple features. The [archive eligibility review](ARCHIVE.md) can proceed independently.

### When to try reinforcement learning

The [independent synthetic assessment](ADAPTIVE-RESULTS.md#f069--should-we-use-monte-carlo-control) gave no basis for adopting the tested Monte Carlo policy. In the [matched experiment](FEEDBACK-PILOT.md#f071--what-the-final-observation-changed), using the next reading helped in five settings, but planning ahead had no supported gain over the matched one-step policy. At the most unequal source fractions even [a choice with hindsight](FEEDBACK-PILOT.md#f073--a-limit-for-all-19-schedules) fell short at one hour. Return to learning after demonstrating that an available observation can reveal the missing information. [F062](ADAPTIVE-OBSERVATION.md#a-limit-on-adaptive-schedules) gives a control for this requirement.

### Next test of background transfer

**Can a measurement taken during the science exposure tell us when the earlier blank has become misleading?** This is the next proposed software study. The [stability test](ADAPTIVE-TRANSFER.md#f078--how-far-the-repeat-held-up) supports a 105-minute RatePair reference at the tested offsets through 0.01 line SD. Both signs of 0.02 failed. A [persistent offset](ADAPTIVE-TRANSFER.md#f077--why-more-time-can-break-a-tie) can eventually make a true tie look like a certain winner.

1. Reproduce the [transfer grid](ADAPTIVE-TRANSFER.md#design). Add changes shared by both paths and changes confined to one path. Keep centre shifts separate from total rate changes. Vary them independently of which region is closer.
2. Compare the original blank, a second ordinary blank, a noisy measurement of the actual background during the observation and a diagnostic with exact knowledge of the residual. An ordinary blank that never sees the change is a negative control. A wavelength reference alone may miss a change in the background spectrum.
3. Charge the monitoring option for lost science photons, read noise and elapsed time. Fit its correction on development sessions only. Report errors in the recovered background and the [ranking screen](#next-decision-after-the-count-replay) separately. Compare against spending that cost on more science.
4. If even the exact correction misses the target, revisit sensitivity or the estimator. If only the exact correction works, quantify the required monitor precision. If the paid monitor helps, compare always using it with selecting it after the first readings. Require a paired improvement over the best preselected simpler schedule before adopting a learned policy.

Freeze a new observation model, action costs, policy inputs, calibration uncertainty, streams and joint decision rule before fresh assessment. The previous draws are now regression data. No monitor has been built or validated.

## 1. Define the quantity being compared

ASAP reports that weighting regions equally changed the sign of a calibration-order difference for eight of 19 PHANGS galaxies. That statistic concerns an abundance proxy. For DFID use a simpler control before interpreting a spectral comparison. [ASAP analysis](https://github.com/clickbytes/ASAP/blob/6d6c13436f10b9c886d2e9b2012d045adb5c9be1/docs/INFORMATION-DISTORTION.md)

For a region with positive total source flux F = A+B define c = (B−A)/F. The contrast of summed fluxes is ΣFc/ΣF. The average regional contrast is Σc/n. In a toy field with (F,c) pairs (9,0.2) and (1,−0.6) the former equals +0.12 and the latter −0.20. Both reverse their relative ordering against a zero-contrast reference. With zero total source flux, contrast is unknown.

Use the flux-weighted quantity as the primary integrated-light target. Report the region-weighted value separately. Test the same masks with equal flux, unequal flux and missing faint regions. Store mask, units, weights and support in each result. Require agreement with both analytical values before adding noise. Reject comparisons across unmatched supports. [DFID fingerprint controls](FINGERPRINT-EVIDENCE-PLAN.md)

## 2. Establish what the observations can identify

PRISM distinguishes local rank from global ambiguity. Beaumont and colleagues compared synthetic molecular-cloud spectra with simulated spatial structures, providing a precedent for testing projection effects directly. [PRISM mathematics](https://github.com/clickbytes/PRISM/blob/0e1f9429df6359a77e59238c7598cd3512f067af/docs/MATHEMATICS.md) · [Beaumont et al.](https://arxiv.org/abs/1310.1929)

Swap the order of two optically thin emitters at fixed apparent fluxes and line profiles. Require identical expected spectra and unknown depth ordering. Then vary contrast and wavelength shift independently at D = 1 and 2 observed line SD. Compare two bins, 16 bins and continuous profiles using noise-weighted derivatives, followed by finite perturbations along nearly degenerate directions. Record the singular values, nuisance parameters and indistinguishable scene pairs. A depth score on the identical pair triggers a leakage investigation. [Spectral information](SPECTRAL-READOUT-INFORMATION.md)

## 3. Validate one virtual instrument against the analytical forecasts

The [count replication protocol](SPECTRAL-COUNT-PROTOCOL.md) fixes the control cases, evaluation streams and decision rules.

The [development replay](COUNT-DEVELOPMENT.md) provides the byte-level reference for the new sampling path. Its four streams per aperture are separate from the earlier NumPy example below.

STScI Pandeia models pixel effects including correlated noise, saturation and inter-pixel capacitance. Use its list of effects to prioritize additions to the existing DFID detector path. [Pandeia overview](https://outerspace.stsci.edu/spaces/PEN/overview) · [DFID detector](INSTRUMENT.md)

Start with D = 2 and 1600 detections per aperture including 50% background. Use the fixed rejection threshold of 48 for the difference in right counts. Draw independent reference and target counts for 10,000 trials per cell. Compare aligned null, aligned contrast 0.25, target-only +0.1 SD null shift and common +0.1 SD null shift against 4.65%, 76.91%, 15.98% and 4.65%. Recompute unrounded probabilities from the report. Use simultaneous 99% binomial prediction bounds with tail probability 0.01/8 per endpoint across four cells. Investigate outliers before fitting new thresholds. [Exact paired model](SPECTRAL-PAIR-FORECAST.md#model-and-test)

Next switch to fixed duration and Poisson totals. Compare equal elapsed time with measured overhead, blank sampling, independent and correlated reads and saturation. Preserve raw frames and all failed trials. Test native coarse readout separately from aggregation of 32 recorded channels. Deliver a per-condition table of power, false alarms, bias, interval coverage, availability and time. Select a mode only on development data.

### Independent count check

A Python reference run with NumPy 2.2.4 produced the following results in the four-cell order above. Columns give the exact probability, simulated rejections among 10,000 pairs and lower and upper prediction limits in counts. This checks sampling against the two-bin calculation. The [standalone .NET replay](COUNT-DEVELOPMENT.md#independent-net-replay) matched the separate F053 fixture. The main simulator replay remains pending.

```text
4.653% 456 403 530
76.906% 7665 7562 7817
15.984% 1638 1489 1710
4.648% 488 402 530
```

```python
import numpy as np
from scipy.stats import binom, norm

def probability(c, shift):
    return .25 + .25 * ((1+c)*norm.cdf(1+shift) + (1-c)*norm.cdf(-1+shift))

rng = np.random.default_rng(20261212)
counts = np.arange(1601)
for c, target_shift, reference_shift in [(0,0,0), (.25,0,0), (0,.1,0), (0,.1,.1)]:
    p = probability(c, target_shift)
    q = probability(0, reference_shift)
    exact = binom.pmf(counts,1600,q) @ binom.sf(counts+47,1600,p)
    difference = rng.binomial(1600,p,10000) - rng.binomial(1600,q,10000)
    hits = np.count_nonzero(difference >= 48)
    low, high = binom.ppf([.00125,.99875],10000,exact).astype(int)
    print(f"{exact:.3%}", hits, low, high)
    assert low <= hits <= high
```

## 4. Measure the sensor and calibration transfer

TRUTH provides optical hardware context. EMVA 1288 Linear describes photon transfer and the response range in which gain estimation applies. Use the reference procedure to design the measurement. [TRUTH hardware](https://github.com/clickbytes/TRUTH/blob/fd136de73c56f5c652c0d8c9f3189bf4a91003b5/docs/HARDWARE.md) · [EMVA 1288 Linear](https://www.emva.org/wp-content/uploads/EMVA1288Linear_4.0Release.pdf)

Use the proposed 758-frame two-session pilot. Estimate gain, dark current, read covariance and clipping from darks and flat pairs. Measure each source alone, the wavelength reference and blank in both positions. Freeze the calibration and predict the second session. Add a matched nonzero-contrast pair with deliberately different backgrounds as an extra block beyond the starter count. Record residuals by field position, intensity and temperature. If a null result moves with detector position, test ABBA routing and include switching and read noise in its cost. Select hardware using measured residuals and elapsed time. [Bench protocol](SPECTRAL-BENCH-PROTOCOL.md)

## 5. Confirm the selected measurement on independent data

The C5 pilot found undercoverage near zero. For posterior methods, simulation-based calibration checks ranks under draws from the assumed generative model. Also test fixed scenes and deliberately misspecified backgrounds to measure sensitivity to model error. [C5](STRATIFIED-COVERAGE-RESULTS.md) · [Talts et al.](https://arxiv.org/abs/1804.06788)

Freeze one primary acquisition and scoring rule. Hold out complete sessions. Use the 312 trials per class example only if independence and the assumed operating rates are defensible. Recalculate for session dependence and unavailable trials. Require simultaneous confidence bounds supporting false alarms at most 5% and power at least 80% for the declared contrast. Report an inconclusive outcome if the bounds miss either target. [Validation budget](SPECTRAL-BENCH-PROTOCOL.md#planning-the-number-of-independent-trials)

## 6. Check transfer to astronomical observations

GERG defines neighbourhood comparisons using complementary tracers. ESO provides PHANGS–MUSE region masks for an initial selection-bias audit. The existing M31 candidate has unresolved S07 eligibility. [GERG programme](https://github.com/clickbytes/GERG/blob/fb958865da5adeff6cd497fa44f8e31014bd3939/docs/PROGRAMME-WINDOW.md) · [ESO data release](https://www.eso.org/cms/eso-archive-news/first-data-release-of-the-phangs-muse-nebular-catalogue.html) · [S07](ARCHIVE.md)

Begin the metadata audit in parallel with step 1. Document permissions, checksums, units, spatial and spectral response and independent exposure lineage. After eligibility review, inject known mixtures into matched backgrounds, degrade resolution and hold out entire galaxies. Compare with a total-flux baseline and shuffled controls. Publish support-specific recovery and uncertainty, leaving unmeasured features unknown. A catalogue derived from the same cube supplies region definitions only for this check.

## 7. Profile the computation on a qualified workload

MOSAIC frames architecture as a trade-off across compute, memory and interconnect. Roofline relates throughput to arithmetic intensity and bandwidth. [MOSAIC](https://github.com/clickbytes/MOSAIC/blob/f60a9ca472b1fc8933517e81327eaaad5b92ad79/README.md) · [Berkeley Lab Roofline](https://amcr.lbl.gov/departments/computer-science-department/ppan/roofline-performance-model/)

Replay a frozen workload with the same inference tolerance, input hashes and precision. Time acquisition modelling, calibration, fitting and scoring separately. Measure peak memory and bytes transferred, including accelerator copies. Compare repeated CPU runs with GPU when available. Require equivalent scientific decisions and report timing dispersion before selecting an architecture. Reserve near-memory or QPU experiments for a measured bottleneck. [Host timing precedent](HOST-TILING.md)

For each completed study, preserve evidence and revisions using the [MATTER record approach](https://github.com/clickbytes/MATTER/blob/4c7fbd0b5ddc7f50d860aff07a456f9bc0b302e7/README.md). Add the outcome and its scope to FINDINGS.md with the run or report link.

### Related external research intake (2026-12-15)

[Middle Ground / Pressure research note](STATIC-SCALAR-INVERSION.md): exploratory external evidence, constraints, negative results and proposed follow-up; no new native claim or completed gate.
