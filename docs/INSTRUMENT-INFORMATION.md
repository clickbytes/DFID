# Which instrument changes what DFID can recover?

Research note and proposed experiments. Two calculations below use hypothetical inputs. No instrument has been tested or selected. The [physical gates](GRAPH-PLAN.md) remain open.

Start with a comparison between two regions on the observed light cone. In matched angular apertures, can we detect a specified difference in the relative contributions of two emission components? Use integrated flux as a baseline. Separately ask whether either component can be assigned a distance. Preserve the observed data (OBS), emission-time interpretation (LC) and common-epoch inference (REF) separately. Carry unsupported quantities as unknown into the fingerprint. A successful spectral test alone cannot validate a REF estimate.

## What the simulator already establishes

The [C-series results](V04-RESULTS.md) show that the preferred sampling changed with scene family. C8 transferred the C7 choice in four of six cells. C5 also found poor posterior coverage near zero. The [detector model](INSTRUMENT.md) acts on a projected image, with a separate ideal probe for the positive control. The [mixed-channel pilot](DEPTH-CHANNEL-PILOT-PLAN.md) asks what happens **if** four depth responses exist. Its per-reading serial cost and dimensionless means cannot predict the photon counts of a parallel camera.

For four equal-weight layers the [analytical operator](DEPTH-CHANNEL-DESIGN.md) preserves the mean and transmits three independent contrasts with gain 1 − a. At a = 0.9, recovering a contrast multiplies its noise SD by ten. In a purely shot-limited experiment with unchanged throughput, compensating would require 100 times the exposure. At a = 1, equal totals have identical likelihoods under this model. With equal prior odds no classifier can beat 50% average accuracy on such a pair. Extra computing power cannot distinguish the pair.

## Calculation 1 · What is a quieter detector worth?

Use the [STScI ACS exposure equation, section 6.3.1](https://www.stsci.edu/files/live/sites/www/files/home/hst/documentation/_documents/acs/acs_ihb_cycle14.pdf#page=121) for independent reads, linear unsaturated response and a known mean background. In an aperture of m pixels let S and B be total source and background electron rates after throughput and quantum efficiency, d the dark rate per pixel, r the RMS read noise per pixel per exposure and T the total live time over L exposures.

    SNR = S T / sqrt((S + B + m d) T + m L r²)

Take S = 1 e⁻/s, B = 4 e⁻/s, m = 9, d = 0.01 e⁻/s/pixel and T = 600 s. There are 600 expected source electrons and 3054 units of counting variance. Background estimation from finite sky pixels would add uncertainty.

| Exposure split | r = 3 e⁻ | r = 1 e⁻ | Zero read noise limit |
|---|---:|---:|---:|
| 60 × 10 s | 6.74 | 10.01 | 10.86 |
| 10 × 60 s | 9.65 | 10.70 | 10.86 |

The same read-noise improvement buys 48% or 11% more SNR depending on cadence. At r = 3 e⁻ the counting and read variances match at m r² / (S + B + m d) = 15.9 s per frame. First test longer exposures where saturation, tracking, transients and drift permit. Compare actual designs at equal elapsed time including dead time. This calculation measures total-flux precision only.

## Calculation 2 · Can spectral channels separate two components?

Consider two known, equally broad Gaussian line templates centred symmetrically around a fixed wavelength. Let D be their separation in units of observed standard deviation, including intrinsic and instrumental width. Split detected photons at the midpoint. Let c be (right component flux − left component flux) divided by their sum. Compare a reference c = 0 with c = 0.25 (62.5% versus 37.5%). The reference is known exactly in this first test. Total intensity is unchanged.

Assume independent Poisson arrivals, a symmetric background with expected counts equal to the source, perfect calibration and negligible read noise. Conditional on N total detections, the right count is binomial with probability p = 1/2 + c g / 4, where g = 2 Φ(D/2) − 1 and Φ is the standard normal CDF. Each right-component photon lands on the right with probability Φ(D/2). The background halves the contrast response. A broadband total alone has identical distributions under both hypotheses.

Reject the null at the smallest right count k with null upper tail at most 5%. The table gives **exact conditional detection power** rounded to three decimals for this prespecified one-sided test.

| N | k | D = 0 | D = 0.5 | D = 1 | D = 2 | D = 4 |
|---:|---:|---:|---:|---:|---:|---:|
| 400 | 217 | 0.049 | 0.124 | 0.244 | 0.523 | 0.771 |
| 1600 | 834 | 0.047 | 0.246 | 0.595 | 0.959 | 0.999 |
| 6400 | 3267 | 0.048 | 0.622 | 0.985 | 1.000 | 1.000 |

At N = 1600, doubling D from one to two crosses an illustrative 80% target. If this costs three quarters of the detections, power drops to 52.3%. Measure throughput alongside resolution. At D = 0 the reported rate is false alarms alone. Rounded 1.000 entries still admit misses. Full spectral fitting can retain more information than this two-bin summary. Unknown velocities, unequal widths, continuum fitting and a noisy second region need separate tests.

Reproduce both tables with Python and SciPy.

```python
from scipy.stats import binom, norm

for reads in (60, 10):
    print([round(600 / (3054 + 9 * reads * r**2)**0.5, 2) for r in (3, 1, 0)])
for n in (400, 1600, 6400):
    k = int(binom.ppf(.95, n, .5)) + 1
    for separation in (0, .5, 1, 2, 4):
        gain = 2 * norm.cdf(separation / 2) - 1
        print(n, k, separation, round(binom.sf(k - 1, n, .5 + .25 * gain / 4), 3))
```

## What would supply depth evidence?

[ESO's MUSE product description](https://www.eso.org/rm/api/v1/public/releaseDescriptions/78) specifies two sky axes and wavelength. [Beaumont et al.](https://arxiv.org/abs/1310.1929) compare position–position–velocity structures with simulated spatial structures in molecular clouds. Use their projection test as a methodological precedent. A line-of-sight velocity can be shared by multiple distances.

Construct two optically thin scenes with identical sky positions, apparent fluxes and line profiles, swapping the order of the emitters along each ray. Keep instrument focus and angular response identical. The full spectra must match even when the two velocities are resolved. A successful depth classifier here indicates leakage. Then introduce independently constrained distances to selected background sources and distance-dependent extinction as a positive control. [Edenhofer et al.](https://arxiv.org/abs/2308.01295) used stellar distance and extinction estimates for local Galactic dust mapping. Transferring that evidence to M31 requires its own distance constraints. Keep the fictional 1 ly cube at 1000 ly separate from GERG SOL-500.

## Proposed sequence and decisions

1. **Establish controls.** Run the proposed synthetic mixed-depth pilot after implementation approval. Keep the exact null pair, ideal probe and projection-only baseline. Archive expected and measured response per contrast. Keep its serial budget isolated from physical forecasts.
2. **Simulate the complete measurement.** Generate sky brightness by position and wavelength. Apply collecting area, angular pixel footprint, wavelength-dependent throughput, spatial point-spread function, line-spread function and detector efficiency exactly once. Integrate over each pixel and exposure, add sky and dark counts, draw Poisson counts, then apply electronic noise, gain, digitization, clipping and masks. Distinguish photon redistribution before counting from electronic coupling after counting. Propagate covariance through resampling. [STScI Pandeia](https://outerspace.stsci.edu/spaces/PEN/overview) is a precedent for pixel-level modelling with correlated noise and saturation.
3. **Compare acquisition strategies.** Use the same entrance aperture, field, scene and elapsed time for broadband imaging, sequential filters and simultaneous dispersed spectra. Track incident, lost and detected photons, detector pixels, read cycles and bytes separately. Parallel pixels share exposure time. A passive splitter cannot deliver the full incident photon stream to each output. Validate the totals against both calculations before introducing real response curves.
4. **Stress inference.** Begin with the table grid. Cross background/source ratios 0.1, 1 and 10 with read noise 1 and 3 e⁻. Inject a wavelength offset of ±0.1 observed SD, a 10% width error and shared gain drift separately, then jointly. Compare fixed templates, fits with calibration uncertainty and a deliberately misspecified fit. For two noisy regions estimate the difference with their shared covariance. Include a zero-flux case where the ratio is undefined. Retain non-detections and report their fraction.
5. **Validate transfer.** Hold out entire scene families, calibration sessions and eventually galaxies. For a candidate external check, [ESO PHANGS–MUSE](https://www.eso.org/sci/publications/announcements/sciann17705.html) provides nebular catalogues and masks. Review underlying cubes for injection and recovery, masks for selection bias and independent exposures for repeatability. Require permission, checksums, units, calibration and disjoint lineage under [S07](ARCHIVE.md) before use. A catalogue derived from the same cube cannot independently verify its reconstruction. The current M31 candidate remains blocked.

### Scoring and stopping rules

For each design publish the smallest detectable contrast at fixed false-alarm rate, bias, RMSE, interval width and empirical coverage by brightness, crowding and scene family. Prespecify the direction or use a two-sided test. Correct for multiple searches if selecting locations or lines after inspection. For a proposed screening experiment use 2500 independent repeats per null and alternative cell, giving worst-case Monte Carlo standard error 0.01. Report binomial confidence bounds. For shared scenes resample whole scenes. Require a lower 95% power bound of at least 0.80 and an upper 95% false-alarm bound at most 0.05 for a positive decision. Tune conservatively on development data, freeze the rule, and flag inconclusive cells. These are proposed screening thresholds.

For local diagnosis whiten the response Jacobian by measured noise covariance, scale columns by declared physical perturbations and inspect singular vectors. Project out freely fitted nuisance directions in the local fixed-covariance Gaussian approximation. Test near-null directions with paired scenes under the full likelihood. For a Gaussian prior covariance C and linear response H with independent additive Gaussian noise covariance V, report expected information in bits as 0.5 log₂ det(I + V⁻¹ᐟ² H C Hᵀ V⁻¹ᐟ²). See [Alexanderian and Saibaba](https://arxiv.org/abs/1711.05878) for Bayesian D-optimal design. Vary the prior and report target-specific uncertainty separately. A high score for brightness can coexist with zero depth information.

## First bench experiment if approved

Borrow a monochrome camera with linear raw output, fixed gain and exposure, a stable diffuse LED source, opaque cover, temperature logging and a mask with edges and point sources. Disable automatic processing. Use [EMVA 1288 Linear release 4](https://www.emva.org/wp-content/uploads/EMVA1288Linear_4.0Release.pdf) as a measurement reference. This abbreviated experiment makes no compliance claim.

- Acquire 30 dark frames at each of five exposure times, then 20 independent flat-field pairs at each of 12 illumination levels through saturation. Repeat on a different day. Log settings, temperature and illumination stability. Randomize level order to reveal drift.
- Estimate temporal variance from half the variance of paired differences. Fit variance versus dark-subtracted mean over the linear region for conversion gain in DN/e⁻. Convert dark noise to electrons, estimate dark-current slope, inspect row and column correlations, dark offsets and pixel response variation. Separate illumination gradients from pixel effects. Absolute quantum efficiency requires calibrated incident photon flux.
- Measure edge and point response across the field. For the spectral arm add a disperser and independently characterized narrow lines. Record each source separately, then blinded mixtures with matched totals. Measure line width, centroid drift, throughput and cross-talk. Use measured templates for bench predictions. Compare simultaneous and sequential acquisition at equal elapsed time.
- Freeze calibration from day one. Predict day-two means, variances, residual correlations and detection curves with uncertainty. If residuals track temperature, position or wavelength, revise the model and reserve a new session for testing. The bench tests measurement and inference only. It cannot certify astronomical depth sensitivity.

Spend next on readout if measured read variance dominates and cadence is fixed, on optical throughput or background control if counting noise dominates, and on an independent observable if the target lies in a null direction. Once a design passes, profile the existing .NET CLI on representative cubes for time per stage, peak memory, bytes moved and retained accuracy. Compare CPU and GPU under the same inference tolerance. Keep near-memory and QPU options contingent on a measured bottleneck.

The paired-region follow-up quantifies how finite reference counts and differential wavelength drift change power and false alarms. See the [paired spectral forecast](SPECTRAL-PAIR-FORECAST.md).

The [proposed spectral bench protocol](SPECTRAL-BENCH-PROTOCOL.md) specifies acquisition controls, capture records and the held-out decision procedure.

## Research handoff

The next experimental decision is which optical setting and extraction to take into a held-out bench test. Start by measuring total source rate, blank rate, line shape and reference transfer in each setting. These quantities jointly determine the usable exposure and should come from the same configuration.

| Decision | Evidence to collect | Forecast and protocol |
|---|---|---|
| Can the instrument separate the two components? | Individual source templates, wavelength reference and blind mixtures with equal totals | [Paired spectral forecast](SPECTRAL-PAIR-FORECAST.md) |
| Does finer acquisition help at the available flux? | Raw frames, per-bin read covariance and elapsed time for physical modes | [Spectral readout information](SPECTRAL-READOUT-INFORMATION.md) |
| Can the blank and calibration measurements transfer? | Independently reset sessions, matched and deliberately mismatched backgrounds, residual gain and centroid errors | [Spectral bench protocol](SPECTRAL-BENCH-PROTOCOL.md) |
| When is the evidence sufficient to choose a mode? | Predictions frozen on development data, held-out false alarms, power and availability for one declared condition | [Validation sample planning](SPECTRAL-BENCH-PROTOCOL.md#planning-the-number-of-independent-trials) |

Use the [two-session starter pilot](SPECTRAL-BENCH-PROTOCOL.md#first-runnable-pilot) to estimate the nuisance terms and select a confirmatory condition. Retain the full raw data so the information lost under each compression can be evaluated on the same exposure. Keep optical depth inference outside this spectral discrimination result. The projected-scene null pair remains the control for distance claims.
