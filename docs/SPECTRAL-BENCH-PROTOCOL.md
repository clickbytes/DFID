# Proposed spectral bench pilot

Estimate how much contrast between two overlapping spectral components survives detector read noise and wavelength drift. The pilot measures three separate effects within the same apparatus. The photon-transfer acquisition measures the detector. Single-source acquisitions measure the spectral response and calibration. Known mixtures test prediction on held-out sessions. This is a draft for a future bench session.

## First runnable pilot

Assign the first two sessions to model development and transfer diagnosis. Use one fixed gain, one detector location pair and two optical settings. Choose actual exposure and illumination levels from the observed linear range. Record every setting as measured or proposed in the capture manifest.

| Session | Block | Count |
|---|---|---:|
| 1 | Darks, five exposure settings and 30 frames each | 150 frames |
| 1 | Flat pairs, 12 intensity settings and 20 pairs each | 480 frames |
| 1 | Source A alone, source B alone, blank and reference, with four repeats in each optical setting | 32 frames |
| 2 | Repeat the 32 spectral baseline frames under a fresh setup | 32 frames |
| 2 | Eight zero-contrast pairs and eight shifted pairs per optical setting | 32 pairs, 64 frames |

This starter version assumes the two regions in a comparison require separate frames. It uses 694 development frames and 64 scored mixture frames. Capture matched darks and extra reference frames in session two if the measured drift demands them, and account for them in elapsed time. The four baseline repeats diagnose gross deviations and leave precision calibration to the count budgets below.

For a background transfer diagnostic, retain central-band counts and totals for each optical blank by path and session. Compare them before pooling. The [blank calculation](BLANK-TRANSFER.md) illustrates how much precision a two-scene comparison can require. Its event budget is separate from the pilot frame count. Check that the blank samples the science background before using it for calibration.

Measure [reference-to-science rate and transfer error](REGISTRATION-CHOICE.md#results) separately. Record whether adjusting the wavelength reference also moves the background. Include switching overhead when comparing the calibrated two-bin and four-bin approaches.

For the first session, estimate the count variance and spatial covariance before selecting a camera mode. For the second, freeze the detector and wavelength model from session one for the primary transfer score. Report any calibration update evaluated on the same second-session data as exploratory. Use the matched-mixture frames to track how null and alternative scores separate. Eight pairs in each truth class cannot certify the 5% false-alarm target. Even with zero false alarms the exact one-sided 95% upper bound is about 31%. Use the resulting measurements to set the budget for a separate validation.

Calculate the schedule using the measured exposure durations, dead time and switching costs. For example, 150 darks at an average 2 s live time, 480 flats at 0.2 s, 128 spectral and mixture frames at 5 s, and 0.5 s of read overhead per frame give approximately 23.6 minutes across the two sessions before optical changes and settling. This is a timing illustration. Faint or strongly attenuated settings can require much longer exposures.

## Acquisition order

| Stage | Capture | Result |
|---|---|---|
| Detector baseline | Darks and flat-field pairs at fixed gain and several exposure times | Conversion gain, temporal noise, clipping, drift and channel covariance |
| Spectral baseline | A-only, B-only, dark and reference-line spectra at each grating setting | Empirical line profiles, background, centroid, width and relative throughput |
| Calibration transfer | Repeated reference plus source captures at the centre and edges of the active detector region | Residual shift between the reference and science traces |
| Held-out pilot | Balanced and shifted mixtures under each setting, randomly ordered and acquired in a later session | Bias, false alarms, power and uncertainty at the predicted contrast |

Use the [instrument study](INSTRUMENT-INFORMATION.md) for detector frame counts and an EMVA 1288 measurement reference. Select A and B after measuring their profiles. Use a dark enclosure, stable illumination and fixed acquisition settings. Verify mixture truth through independent monitoring of source contributions before applying attenuation or combining their light. A prescribed drive current alone does not establish a known optical flux. If the measured line profiles depart from the Gaussian model, predict from the measured templates and record their separation and widths.

## Design and controls

- Start with two separations near 1 and 2 observed line SD. Target expected source-plus-background counts of 40, 400 and 6400 electrons per aperture where the detector can operate without clipping. Treat these as settings estimated from independent calibration. Retain every scored exposure, including weak realizations.
- Test contrast zero and 0.25 at matched total source flux. Include A-only and B-only captures for template and cross-talk checks. Randomize condition order within session. Keep truth labels unavailable to the fitting stage during held-out analysis.
- Preserve full raw spectra. Compare offline 2, 4 and 16 channels from the same raw frames, with propagated uncertainty. Add coarse acquisition as a separate arm only if the instrument groups charge before readout or reads fewer physical channels. Match elapsed time, optical feed and extraction aperture when comparing [physical readout modes](REGISTRATION-READOUT.md#results).
- As an exploratory secondary analysis, compare [four and six offline bins](FOUR-BIN-SCORE.md#results-for-separate-edges) at boundaries fixed from development templates. Report how much of each exterior tail the detector records. If the required band is truncated, [recompute the quotas and probabilities](DETECTOR-WINDOW.md) before applying the score.
- Fit baseline, centroid transfer and noise model on development captures. Repeat shared and differential wavelength-shift conditions on the evaluation session. Record measured residual shift with uncertainty. The forecast tolerances of 0.0054 and 0.0845 line SD describe particular ideal two-bin tests at 6400 detections per region. They are reference values for sensitivity tests.
- Run the broadband sum as the negative control when apparent totals match. Use the measured full spectrum with an independently constrained shift as the positive control. Keep shifts and calibration labels out of the analysis input except where the arm explicitly supplies them.

## Capture manifest

Use one row per raw exposure. Record the acquisition ID, session and block IDs, UTC timestamp, raw path and SHA-256, arm, requested duration, measured live integration time, timing uncertainty, elapsed seconds, readout and switching overhead, gain setting, detector temperature, channel mode, detector position, wavelength calibration ID, aperture and background definitions. Retain reference captures and bad-channel masks as linked records. A truth table keyed by acquisition ID contains realized source rates, contrast, uncertainty and applied shift. Predictions retain the frozen calibration ID and declare their supported estimand, interval, score and abstention status. Unknown entries have explicit status fields.

## Decision procedure

Use the first session to estimate calibration and simulate the second session from those estimates. Freeze decision thresholds and code revision before decoding held-out labels. Compare predicted and observed residual variance, read covariance, contrast bias, interval coverage and detection rates. Report all results by acquisition arm and count budget. Use binomial confidence intervals for independent trials and account for session effects by holding out complete sessions. A pilot with too few independent trials for a meaningful confidence bound can estimate rates for a subsequent validation run.

For a positive detection result, the proposed screening targets are an upper 95% confidence bound of 5% on false alarms and a lower 95% confidence bound of 80% on power for the fixed contrast. A variance or drift discrepancy first points to measurement-model revision. A failure confined to the low-signal fine readout arm motivates a comparison with coarse physical readout at matched elapsed time. Report calibration transfer failures even when a spectral fit converges. Reserve a fresh evaluation session after each model revision.

The [paired forecast](SPECTRAL-PAIR-FORECAST.md) provides the operating-point calculations. The [readout study](SPECTRAL-READOUT-INFORMATION.md) provides the shape, allocation and low-light comparisons. Report which assumptions held in the bench data and which tests remain conditional on synthetic profiles.

## Planning the number of independent trials

Select one primary acquisition condition before validation. For simultaneous 95% confidence on the false-alarm and power claims, use exact one-sided 97.5% bounds for each rate. The table gives the first tested equal sample size per truth class with at least an 80% chance of passing both bounds at the assumed true rates. Each trial is a fresh end-to-end comparison, including the noisy reference spectrum if the analysis uses one.

| True false-alarm rate | True power | Trials per class | Maximum false alarms | Minimum detections | Chance of passing both |
|---:|---:|---:|---:|---:|---:|
| 1% | 95% | 142 | 2 | 124 | 82.9% |
| 2% | 90% | 312 | 8 | 264 | 82.3% |
| 3% | 85% | 829 | 29 | 686 | 80.1% |

For the middle scenario, plan 624 comparisons for the primary condition. If every comparison requires two independent spectra, this is 1248 science and reference captures before calibration overhead. Repeated digital groupings of a single capture do not increase the trial count. Shared reference frames or session-level effects may induce dependence. The binomial budget applies to independent comparisons, so estimate session variation in the pilot before choosing a final design. Additional confirmatory conditions require their own error allocation.

Reproduce with exact binomial tails. The chance of passing both criteria is the product of the two acceptance probabilities for independent null and alternative samples. Search every integer sample size because discreteness can change the chance of passing unevenly.

```python
from scipy.stats import binom

for false_alarm, power in ((.01, .95), (.02, .90), (.03, .85)):
    for n in range(1, 5000):
        maximum_false = int(binom.ppf(.025, n, .05))
        if binom.cdf(maximum_false, n, .05) > .025:
            maximum_false -= 1
        minimum_true = int(binom.isf(.025, n, .8)) + 1
        pass_chance = (
            binom.cdf(maximum_false, n, false_alarm)
            * binom.sf(minimum_true - 1, n, power)
        )
        if pass_chance >= .8:
            print(n, maximum_false, minimum_true, f"{pass_chance:.1%}")
            break
```

## Sensitivity to shared session conditions

Use a beta-binomial sensitivity model. In each session and truth class let the probability fluctuate around p, with intraclass correlation ρ. Different sessions and truth classes are independent for this calculation. A session with m comparisons has variance mp(1−p)[1+(m−1)ρ]. The model represents unobserved between-session changes in noise or calibration. Its correlation values are hypothetical.

At 24 sessions of 13 trials per class, retain the independent-trial thresholds of at most 8 false alarms and at least 264 detections. If ρ = 0.02, the acceptance probabilities at the respective boundary rates of 5% and 80% become 3.78% and 3.50%. At ρ = 0.10 they become 9.42% and 8.82%. In both cases each probability exceeds its allocated 2.5% error.

Recompute both thresholds under the sensitivity model and scan the number of sessions. Evaluate passing probability at true false-alarm and power rates of 2% and 90%.

| Correlation ρ | Sessions of 13 per class | Total trials per class | Maximum false alarms | Minimum detections | Chance of passing both |
|---:|---:|---:|---:|---:|---:|
| 0.02 | 30 | 390 | 10 | 330 | 81.5% |
| 0.10 | 50 | 650 | 17 | 550 | 80.9% |

Estimate between-session variation from a pilot with independently repeated setup and calibration. If both truth classes share session conditions, the product calculation for passing probability also needs a joint dependence model. Reuse the simultaneous confidence allocation for the individual rates, and validate the session model before using these figures in a confirmatory design.

```python
import numpy as np
from scipy.stats import betabinom

trials = 13
counts = np.arange(trials + 1)
for correlation in (.02, .10):
    concentration = (1 - correlation) / correlation
    session_mass = [
        betabinom.pmf(counts, trials, p * concentration, (1 - p) * concentration)
        for p in (.05, .80, .02, .90)
    ]
    total_mass = [np.ones(1) for _ in session_mass]
    for sessions in range(1, 151):
        total_mass = [np.convolve(a, b) for a, b in zip(total_mass, session_mass)]
        if sessions == 24:
            print("fixed thresholds", total_mass[0][:9].sum(), total_mass[1][264:].sum())
        lower_bins = np.searchsorted(np.cumsum(total_mass[0]), .025, side="right")
        upper_bins = np.searchsorted(np.cumsum(total_mass[1][::-1]), .025, side="right")
        n = trials * sessions
        minimum_true = n + 1 - upper_bins
        chance = total_mass[2][:lower_bins].sum() * total_mass[3][minimum_true:].sum()
        if chance >= .8:
            print(sessions, n, lower_bins - 1, minimum_true, f"{chance:.1%}")
            break
```

## Precision and coverage of the reference transfer

Measure reference centroids alongside science-trace centroids using the same stable input in a calibration sequence. Fit any position and temperature adjustment on development data. On held-out sessions, predict the science shift from the reference and measure the residual in wavelength and science line SD. Retain the centroid measurement variance separately from the transfer scatter. Use repeated captures within each session to diagnose read noise and repeatability. Use independently reset sessions to evaluate extremes of the transfer residual.

The two-bin forecast at 6400 detections per region gives residual shift bounds of 0.0054 line SD for D = 1 and 0.0845 line SD for D = 2. To resolve those shifts in a calibration measurement, a useful precision target is a 95% Gaussian measurement half-width no larger than the bound. For an ideal Gaussian calibration line with the same width as the science line, the centroid standard deviation is 1/√N in line SD units. The table gives the implied calibration photon counts.

| Shift bound | One centroid compared with an exact wavelength | Two independently measured centroids, photons per centroid |
|---:|---:|---:|
| 0.0054 line SD | 131,738 | 263,475 |
| 0.0845 line SD | 539 | 1077 |

For another line width, multiply the unrounded counts by the squared ratio of its width to the science line width. The calculation uses signal photons and assumes no background, pixel sampling penalty, read noise or systematic bias. It estimates the precision of the calibration measurement and cannot certify the physical residual bound. If measurement error occupies most of the tolerance, increase reference counts or report that transfer stability is unresolved.

Report session-level exceedances of the tolerance as an additional diagnostic. With zero exceedances in 59 independent sessions, the exact one-sided 95% upper bound on the exceedance rate is below 5%. A 1% upper bound takes 299 independent sessions with zero exceedances. Repeated centroids within a session do not satisfy this independence assumption. This diagnostic estimates a tail rate under repeatable conditions. The power guarantee of a deterministic shift bound requires separate justification if rare excursions are possible.

```python
from math import ceil, log
from statistics import NormalDist

z = NormalDist().inv_cdf(.975)
for tolerance in (.0054, .0845):
    one = (z / tolerance)**2
    print(tolerance, ceil(one), ceil(2 * one))

for allowed_exceedance in (.05, .01):
    print(allowed_exceedance, ceil(log(.05) / log(1 - allowed_exceedance)))
```

## Test whether exchanging detector positions cancels background bias

Where the bench allows both inputs to be routed to either detector position, compare fixed routing with four equal live exposures in the order ABBA. In orientation A the target occupies position 1 and the reference position 2. In B their positions are exchanged. In every exposure compute the signed spectral difference in target-minus-reference order, then sum across exposures. The detector-fixed differential background enters with signs (+1, −1, −1, +1). For equally spaced exposure midpoints, these signs cancel a constant differential offset and its linear drift over a block.

For a hypothetical detector-fixed background term b(t) = b₀ + b₁t + b₂t², place the midpoints at t = s(−3/2, −1/2, 1/2, 3/2). The residual background rate after summing and dividing by total live time is b₂s². Two exposures in order AB cancel b₀ but leave a contribution from b₁. If the four live times or midpoint spacings differ, evaluate the actual signed time moments instead of assuming cancellation.

| Effect | Control in the acquisition |
|---|---|
| Detector-position background or dark offset | Blank ABBA blocks and an exchanged block starting with B |
| Gain or throughput mismatch | Single-source measurements at both positions, with matched apertures and fitted throughput |
| Science-path background that moves with the input | Blank measurements through each input path |
| Wavelength response that varies by position | Reference calibration in both positions |
| Source change during the block | Independent source monitor and recorded midpoint times |

The fixed-exposure forecast gives a 192 s advantage for the higher-resolution arm in one ideal counting example. With two routing transitions in an ABBA block, this permits up to 96 s per transition if there is no incremental overhead from the extra reads or reference exposures. More reads also add electronic noise, so use the measured covariance and full elapsed time in the actual comparison. Swapping cancels the shared detector-fixed contribution under the stated assumptions. It leaves background counting noise and any unresolved residual curvature.

Use balanced mixtures to test false alarms in fixed routing and exchanged routing. Keep the two modes at matched total live time for the measurement diagnosis, and matched elapsed time for the operational comparison. Record the signed residual across held-out blocks. Compare it with the [background transfer budget](SPECTRAL-PAIR-FORECAST.md#background-transfer-tolerance) only for the matching count, noise and throughput assumptions.

## Precision budget for differential gain calibration

Illuminate both detector positions with the same stable spectrum and measure right and left bin counts. An estimator for differential antisymmetric gain error is half the difference between the two log right-to-left ratios. Near matched gains and equal illumination, with N accumulated independent photoelectrons in each of the four position-bin measurements, the delta method gives variance approximately 1/N. The factor of one half in the estimator combines four terms, each with variance 1/N.

| Target 95% measurement half-width | Photoelectrons per position-bin | Frames at 20,000 e⁻ per position-bin | Frames at 5000 e⁻ per position-bin |
|---:|---:|---:|---:|
| 0.075% | 6,829,261 | 342 | 1366 |
| 0.20% | 960,365 | 49 | 193 |
| 0.50% | 153,659 | 8 | 31 |

The first row matches the illustrative [differential response budget](SPECTRAL-PAIR-FORECAST.md#differential-detector-response-can-imitate-line-contrast). The counts are ideal shot-noise estimates for a single operating point. Each frame in the table contributes data to all four position-bin measurements. For n frames with expected count μ per bin per frame and independent bin read RMS r, the variance is approximately (μ+r²)/(nμ²). Use the covariance of the four log counts if illumination, electronics or extraction induce shared errors.

Include exposures at the intended signal level. Test calibration transfer using held-out levels and sessions. Report the measured bias and its interval separately from the precision implied by repeated frames. A confidence half-width equal to the full systematic budget leaves little room for a measured nonzero bias. Combine residual gain and background budgets before predicting the comparison outcome.

```python
from math import ceil
from statistics import NormalDist

z = NormalDist().inv_cdf(.975)
for tolerance in (.00075, .002, .005):
    count = (z / tolerance)**2
    print(ceil(count), ceil(count / 20_000), ceil(count / 5_000))
```

## Unusable captures and abstentions

Keep every scheduled evaluation comparison in the manifest. Record whether it produced a detection, a valid non-detection or an unavailable decision. Missing captures and invalid calibrations are examples of unavailable decisions. Report availability by truth class and by session. For end-to-end power, count an unavailable positive case as a missed detection. For operational false alarms, count only detections in the null class and use all scheduled null comparisons as the denominator. Also report conditional false alarms among available comparisons. For a conservative sensitivity analysis, treat every unavailable null comparison as a false alarm.

For illustration, keep the 312 trials per class and thresholds of at most 8 false alarms and at least 264 detections. Assume independent outcomes, a common unavailability probability a, and false-alarm and detection probabilities of 2% and 90% among available cases. End-to-end power is 0.90(1−a). The two null analyses use rates 0.02(1−a) and a+0.02(1−a), respectively.

| Unavailability | End-to-end power | Chance of passing both, operational | Chance of passing both, conservative |
|---:|---:|---:|---:|
| 0% | 90.00% | 82.3% | 82.3% |
| 1% | 89.10% | 82.5% | 41.2% |
| 2.5% | 87.75% | 80.6% | 5.9% |
| 5% | 85.50% | 60.4% | 0.04% |
| 10% | 81.00% | 5.1% | <0.001% |

The slight improvement in operational passing chance at 1% occurs because unavailable null cases cannot fire an alarm, even as the positive detection rate falls. This is a reason to report availability explicitly. If a separate availability requirement matters for the instrument, set it before validation and include it in the sampling plan. The table assumes equal unavailability by class and does not model failures shared within a session.

```python
for unavailable in (0., .01, .025, .05, .10):
    power = .90 * (1 - unavailable)
    detected = binom.sf(263, 312, power)
    false_alarm = .02 * (1 - unavailable)
    operational = detected * binom.cdf(8, 312, false_alarm)
    conservative = detected * binom.cdf(8, 312, false_alarm + unavailable)
    print(f"{power:.2%}", f"{operational:.2%}", f"{conservative:.3%}")
```

## Selection among readout and optical modes

Use the starter sessions to compare optical settings and offline channel groupings. Then freeze the choice of one confirmatory condition before acquiring its validation data. Offline groupings of the same raw frames are paired treatments. Do not select the best observed validation condition and reuse its unadjusted confidence bounds.

If the study needs simultaneous claims for M conditions, allocate 0.05/(2M) to each one-sided bound. The union bound holds even if modes share raw captures. The following sensitivity calculation assumes independent null and alternative comparisons within each condition and true rates of 2% false alarms and 90% power. It targets at least 80% chance that an individual condition passes both of its adjusted bounds.

| Confirmatory conditions M | Trials per class per condition | Maximum false alarms | Minimum detections | Per-condition chance to pass |
|---:|---:|---:|---:|---:|
| 1 | 312 | 8 | 264 | 82.3% |
| 2 | 363 | 9 | 308 | 80.4% |
| 6 | 484 | 12 | 411 | 82.3% |
| 12 | 536 | 13 | 456 | 80.8% |

For two optical settings and three offline groupings per setting, the six-condition option requires 484 comparisons per class per optical setting if all three groupings can reuse each setting's frames. The sample size applies to the marginal chance to pass in a single condition. The probability that all conditions pass depends on their joint outcomes. If that is the objective, design the study to that joint target.

```python
for modes in (1, 2, 6, 12):
    alpha = .05 / (2 * modes)
    for n in range(1, 5000):
        maximum_false = int(binom.ppf(alpha, n, .05))
        if binom.cdf(maximum_false, n, .05) > alpha:
            maximum_false -= 1
        minimum_true = int(binom.isf(alpha, n, .80)) + 1
        chance = binom.cdf(maximum_false, n, .02) * binom.sf(minimum_true - 1, n, .90)
        if chance >= .8:
            print(modes, n, maximum_false, minimum_true, f"{chance:.1%}")
            break
```
