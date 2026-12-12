# Spectral recovery with two noisy regions

The [instrument study](INSTRUMENT-INFORMATION.md) used an exactly known reference spectrum for its conditional power calculation. Here both regions are measured. Each region contributes N detected events including background. All other assumptions from the original two-bin calculation apply, except for an optional wavelength zero-point error.

## Model and test

Let D be the separation in observed line standard deviations, c the normalized component contrast and b the displacement of both lines toward the right bin in the same units. The probability of a right-bin count is

    p(D,c,b) = 1/4 + [(1+c) Φ(D/2+b) + (1−c) Φ(−D/2+b)] / 4.

Background remains symmetric about the bin boundary. The two right counts are independent conditional on their totals and fixed calibration offsets. For equal N the test rejects when the target right count exceeds the reference right count by at least k. Choose k with a null tail at most 5% for balanced, aligned regions. This is a fixed-design test of the specified null. Other baseline contrasts, unequal counts and search over multiple lines require separate calibration.

| N per region | k | Separation D | Power for c = 0.25 | False alarms with target offset +0.1 | False alarms with shared offset +0.1 |
|---:|---:|---:|---:|---:|---:|
| 400 | 24 | 1 | 16.2% | 12.2% | 4.8% |
| 400 | 24 | 2 | 32.4% | 9.3% | 4.8% |
| 1600 | 48 | 1 | 37.2% | 24.7% | 4.6% |
| 1600 | 48 | 2 | 76.9% | 16.0% | 4.6% |
| 6400 | 94 | 1 | 85.4% | 63.2% | 4.9% |
| 6400 | 94 | 2 | 99.9% | 38.8% | 4.9% |

The aligned false-alarm rates are 4.83%, 4.65% and 4.92% for the three counts. At 1600 events per region and D = 2, the second noisy measurement drops power from 95.9% to 76.9%. With a differential offset, collecting more events makes the systematic bias easier to detect as an apparent difference. An identical shift cancels the mean difference under the specified null. That cancellation depends on identical response and background assumptions.

## Laboratory implication

Use stable reference lines in each acquisition or interleave acquisitions and estimate differential drift. Include null pairs measured across positions and sessions. Compare the observed false-alarm rate to this forecast after fitting calibration on a separate session. The table uses fixed offsets and zero read noise. Publish the offset distribution and propagate its uncertainty before using the forecast for instrument selection.

## Sensitivity to a bounded calibration error

Keep the reference aligned and suppose the target offset lies anywhere in [−0.1, +0.1] line SD. Since the right-bin probability increases monotonically with offset, the highest false-alarm rate occurs at +0.1 and the lowest power occurs at −0.1. Choose the smallest integer threshold meeting the 5% limit at the worst null offset.

| N per region | Separation D | Threshold for bounded drift | Power when aligned | Lowest power over offset range |
|---:|---:|---:|---:|---:|
| 400 | 1 | 31 | 6.9% | 2.4% |
| 400 | 2 | 29 | 20.9% | 12.4% |
| 1600 | 1 | 76 | 9.4% | 1.0% |
| 1600 | 2 | 67 | 52.5% | 26.4% |
| 6400 | 1 | 207 | 17.3% | 0.2% |
| 6400 | 2 | 171 | 96.5% | 66.6% |

Among these six cases, none reaches 80% worst-case power. At 6400 events and D = 1, the worst alternative has a smaller expected count difference than the worst null. This happens because their right-bin probabilities are 0.5062 and 0.5176, respectively. Within this two-bin model the sets of possible right-bin probabilities overlap, so a uniformly reliable test needs additional calibration information. These bounds apply to a fixed target offset range and the stated background model.

## Calibration target for 80% power

Invert the worst-case power calculation to find the largest tolerable absolute target offset. A threshold exists only if the power at zero offset already reaches 80%. As the offset bound grows, the required count threshold can only increase and the worst-case power can only decrease.

| N per region | Separation D | Largest allowed offset in line SD |
|---:|---:|---:|
| 400 | 1 or 2 | Target missed at zero drift |
| 1600 | 1 or 2 | Target missed at zero drift |
| 6400 | 1 | 0.0054 |
| 6400 | 2 | 0.0845 |

To express the result in wavelength units, multiply the tabulated bound by the observed line SD. For Gaussian profiles the SD equals the full width at half maximum divided by approximately 2.355. The bound is on the residual **differential** shift after calibration, under the aligned reference assumption. A bench measurement needs enough precision to test that bound across repeated acquisitions.

## Reproduce the calculation

The upper tail sums over every possible reference right count. This calculation uses Python, NumPy and SciPy.

```python
from bisect import bisect_left

import numpy as np
from scipy.stats import binom, norm

def right_probability(separation, contrast, offset):
    half = separation / 2
    return .25 + .25 * (
        (1 + contrast) * norm.cdf(half + offset)
        + (1 - contrast) * norm.cdf(-half + offset)
    )

for n in (400, 1600, 6400):
    reference_counts = np.arange(n + 1)

    def tail(threshold, target_p, reference_p=.5):
        reference_mass = binom.pmf(reference_counts, n, reference_p)
        target_tail = binom.sf(reference_counts + threshold - 1, n, target_p)
        return np.dot(reference_mass, target_tail)

    k = next(k for k in range(1, n + 1) if tail(k, .5) <= .05)
    for separation in (1, 2):
        alternative = right_probability(separation, .25, 0)
        shifted = right_probability(separation, 0, .1)
        rates = (tail(k, .5), tail(k, alternative), tail(k, shifted),
                 tail(k, shifted, shifted))
        print(n, k, separation, *(round(rate * 100, 2) for rate in rates))

        robust_k = next(j for j in range(k, n + 1) if tail(j, shifted) <= .05)
        worst_alternative = right_probability(separation, .25, -.1)
        print(robust_k, round(100 * tail(robust_k, alternative), 1),
              round(100 * tail(robust_k, worst_alternative), 1))

        if tail(k, alternative) < .8:
            continue
        low, high = 0., .1
        for _ in range(32):
            bound = (low + high) / 2
            null_p = right_probability(separation, 0, bound)
            worst_p = right_probability(separation, .25, -bound)
            threshold = k + bisect_left(
                range(k, n + 2), -.05, key=lambda count: -tail(count, null_p)
            )
            if tail(threshold, worst_p) >= .8:
                low = bound
            else:
                high = bound
        print("offset bound", round(low, 6))
```

## Throughput needed to justify higher spectral resolution

Scan 100 to 16,000 detections per region in steps of 100. At each point use the deterministic count threshold for the worst null offset and score the worst alternative offset. Report the first tested count reaching 80% power. Compare designs at equal elapsed time with each rate including background. This comparison assumes both designs preserve the same source-to-background ratio.

| Maximum residual drift in line SD | D = 1 first passing count | D = 2 first passing count | D = 2 count as fraction of D = 1 count |
|---:|---:|---:|---:|
| 0 | 5400 | 1800 | 0.333 |
| 0.025 | 13,600 | 2400 | 0.176 |
| 0.05 | No pass through 16,000 | 3400 | — |
| 0.1 | No pass through 16,000 | 9300 | — |

At a residual drift bound of 0.025 observed line SD in both designs, the higher-resolution arm meets the target in about the same live time if its usable detection rate is 17.6% of the lower-resolution rate. With zero drift the corresponding rate is 33.3%. These figures use the first passing grid points as exposure settings. The observations stop at fixed detected counts for this conditional model. To forecast performance at fixed elapsed time, integrate over the joint count distribution and include detector readout, overhead and any change in sky background. If improving resolution changes the observed profile width, convert a shared drift in wavelength units into the separate line SD units before comparing.

The following code adds the count scan to the preceding reproduction. The convolution gives the distribution of target right count plus N minus reference right count. The rejected bins are the largest counts whose combined null mass stays within 5%.

```python
from scipy.signal import fftconvolve

def worst_power(n, separation, bound):
    counts = np.arange(n + 1)
    reference = binom.pmf(counts, n, .5)[::-1]

    def distribution(contrast, offset):
        p = right_probability(separation, contrast, offset)
        return fftconvolve(binom.pmf(counts, n, p), reference).clip(0)

    null = distribution(0, bound)
    alternative = distribution(.25, -bound)
    rejected_bins = np.searchsorted(np.cumsum(null[::-1]), .05, side="right")
    return alternative[len(alternative) - rejected_bins:].sum()

for bound in (0, .025, .05, .1):
    for separation in (1, 2):
        passing_count = next(
            (n for n in range(100, 16001, 100)
             if worst_power(n, separation, bound) >= .8),
            None,
        )
        print(bound, separation, passing_count)
```

The [spectral readout comparison](SPECTRAL-READOUT-INFORMATION.md) estimates how much line-shape information is retained when the raw spectrum is available.

## Elapsed-time budget for the resolution comparison

Let R be the usable event rate in the D = 1 arm, qR the rate in the D = 2 arm, and O₁ and O₂ their respective elapsed overheads per comparison. Use the first passing grid counts N₁ and N₂ as exposure settings. The D = 2 arm is faster when

    O₂ − O₁ < (N₁ − N₂/q) / R.

Both rates must include the same source-to-background ratio used in the conditional forecast. Include calibration, settling and readout time in the overhead. Measure the live duration and each overhead separately. In a paired observation with both apertures read simultaneously, apply the count budgets per aperture. For separate sequential captures, apply their respective rates and add both exposure durations.

The table assumes simultaneous acquisition of both apertures and a hypothetical reference rate R = 10 events/s per aperture. Each entry is the maximum additional overhead the higher-resolution arm can incur while tying elapsed time. Negative entries mean it must save overhead elsewhere to tie.

| Residual drift in line SD | D = 2 relative rate q = 0.20 | q = 0.25 | q = 0.50 |
|---:|---:|---:|---:|
| 0 | −360 s | −180 s | 180 s |
| 0.025 | 160 s | 400 s | 880 s |

At q = 0.20 and drift bound 0.025, the live times are 1360 s for D = 1 and 1200 s for D = 2. A D = 2 calibration duty of 15% of total elapsed time, with no D = 1 overhead, would extend the higher-resolution elapsed time to approximately 1412 s and reverse the ranking. With other overheads absent, that arm can devote at most 160/1360 ≈ 11.8% of its elapsed time to calibration and still tie. The objective here is time to nominal counts. A fixed elapsed test still needs the distribution of delivered counts and realized calibration errors.

In the lab, log the rates and duty cycle together with the achieved residual drift for each arm. Changing calibration duty can change the drift bound and therefore the required count. Recompute the count target for the measured operating point before choosing an acquisition mode.

## Forecast for a fixed exposure with random photon totals

For a fixed live time T, model the two bin counts in each aperture as independent Poisson variables with mean total N = RT per aperture. Under a constant total rate, use the statistic (target right + reference left) − (target left + reference right). Its distribution is Skellam, the difference of two independent Poisson variables with means N(p+0.5) and N(1.5−p), with p given by the target right-bin probability. The aligned reference has p = 0.5. Include every exposure without conditioning on a detected total.

Use the same bounded drift of 0.025 line SD. Set the rejection threshold from the +0.025 null and score power at −0.025. Search live times in one-second increments.

| Separation D | Events/s per aperture | First passing live time | Count-difference threshold | Worst-case power |
|---:|---:|---:|---:|---:|
| 1 | 10 | 1352 s | 390 | 80.01% |
| 2 | 2 | 1160 s | 127 | 80.03% |

The higher-resolution arm has 192 s of overhead headroom, about 14.2% of the lower-resolution elapsed time with zero baseline overhead. The earlier conditional calculation gave 160 s, with a different statistic and a coarser count grid. The fixed-exposure result assumes equal known rates for the two apertures within an arm, equal background ratios and negligible read noise. A rate imbalance produces a changed response and must be represented in the likelihood or bounded in calibration.

Append the following to the paired forecast reproduction.

```python
import numpy as np
from scipy.stats import skellam

seconds = np.arange(1, 1501)
for separation, rate in ((1, 10), (2, 2)):
    expected = rate * seconds

    def count_difference(contrast, offset):
        p = right_probability(separation, contrast, offset)
        return skellam(expected * (p + .5), expected * (1.5 - p))

    null = count_difference(0, .025)
    threshold = null.isf(.05) + 1
    power = count_difference(.25, -.025).sf(threshold - 1)
    first = np.flatnonzero(power >= .8)[0]
    print(separation, seconds[first], int(threshold[first]), f"{power[first]:.2%}")
```

## Background can reverse the preferred design

Extend the fixed-time calculation to separate source and background rates S and B per aperture. Let f(c,b) be the source-only probability of a right-bin event. The Skellam means are T(S+B+δ) and T(S+B−δ), where δ = S[f(c,b)−0.5]. Symmetric background adds variance without contributing contrast. Keep source rate and residual drift fixed within the high-resolution arm while varying background.

| Separation D | Source e⁻/s | Background e⁻/s | First passing live time | High-resolution overhead headroom |
|---:|---:|---:|---:|---:|
| 1 | 5 | 5 | 1352 s | Reference |
| 2 | 1 | 0.25 | 728 s | 624 s |
| 2 | 1 | 1 | 1160 s | 192 s |
| 2 | 1 | 2 | 1738 s | −386 s |
| 2 | 1 | 4 | 2886 s | −1534 s |

The high-resolution instrument in this example keeps 20% of the source events. It wins if its symmetric background is one event per second and loses if that rises to two. Higher total event rate can therefore indicate a worse measurement. Measure the blank aperture and each signal component separately for each optical setting. Asymmetric background or uncertainty in its spectral shape requires additional nuisance terms.

```python
seconds = np.arange(1, 5001)
settings = ((1, 5, 5), (2, 1, .25), (2, 1, 1), (2, 1, 2), (2, 1, 4))
for separation, source, background in settings:
    def count_difference(contrast, offset):
        half = separation / 2
        source_right = (
            (1 + contrast) * norm.cdf(half + offset)
            + (1 - contrast) * norm.cdf(-half + offset)
        ) / 2
        delta = source * (source_right - .5)
        return skellam((source + background + delta) * seconds,
                       (source + background - delta) * seconds)

    threshold = count_difference(0, .025).isf(.05) + 1
    power = count_difference(.25, -.025).sf(threshold - 1)
    first = np.flatnonzero(power >= .8)[0]
    print(separation, source, background, seconds[first])
```

## Differential background and blank subtraction

Retain S = B = 1 e⁻/s per aperture, D = 2 and a residual wavelength drift bound of 0.025 line SD. Let ν be the target-minus-reference difference between the two background bins, in electrons per second. It adds Tν to the expected count difference. When the total rates are unchanged, the two Skellam means change by ±Tν/2.

At the nominal operating point of 1160 s and threshold 127, a positive residual ν of 0.02 e⁻/s increases the worst-case null rejection probability from 5.00% to 9.50%. For example, a small positive shift of background counts toward the right target bin can produce this difference while preserving the total background.

An independent blank measurement of each aperture, matched in exposure time to science, cancels the mean background difference if the background is stable. Subtract the blank count difference from the science count difference. The Skellam means each gain BT. With the new threshold the minimum tested live time for 80% worst-case power is 1738 s for science and 1738 s for the blank. This is 3476 s if acquired sequentially. A simultaneous blank can help if it samples the same background response. That equivalence should be tested using dark and blank apertures across detector positions. Blank subtraction removes the mean contribution and adds counting uncertainty.

Append the following code to the fixed-exposure reproduction. The extra variance term assumes independent, equal-exposure blank readings in both apertures. The asymmetric example leaves the blank absent.

```python
seconds = np.arange(1, 3001)

def comparison(contrast, offset, blank_rate=0., residual_background=0.):
    source_right = (
        (1 + contrast) * norm.cdf(1 + offset)
        + (1 - contrast) * norm.cdf(-1 + offset)
    ) / 2
    delta = source_right - .5 + residual_background / 2
    return skellam((2 + blank_rate + delta) * seconds,
                   (2 + blank_rate - delta) * seconds)

for blank in (0., 1.):
    null = comparison(0, .025, blank)
    threshold = null.isf(.05) + 1
    power = comparison(.25, -.025, blank).sf(threshold - 1)
    first = np.flatnonzero(power >= .8)[0]
    print(blank, seconds[first], int(threshold[first]), f"{power[first]:.2%}")
    if blank == 0:
        shifted = comparison(0, .025, residual_background=.02)
        print(f"{shifted.sf(threshold - 1)[first]:.2%}")
```

## Parallel blank apertures

Average m independent blank apertures for each science aperture. Each blank is recorded over the same live duration T and has the same expected background per aperture. Blank subtraction adds 2BT/m to the variance of the count difference. The science contribution is 2(S+B)T. With the null-to-alternative difference in mean statistic per second Δ, the normal approximation gives

    T ≈ [Φ⁻¹(.95) + Φ⁻¹(.80)]² [2(S+B) + 2B/m] / Δ².

Use S = B = 1 e⁻/s, D = 2 and the same drift bounds as above. The exact Skellam results provide two anchors. The approximation gives 1153 s with perfectly known background versus 1160 s in the preceding exact scan. At one blank per science aperture it gives 1730 s versus 1738 s exactly.

| Independent blanks per science aperture | Approximate live exposure |
|---:|---:|
| 1 | 1730 s |
| 2 | 1442 s |
| 4 | 1297 s |
| 8 | 1225 s |
| Perfectly known background | 1153 s |

Four matched parallel blanks recover about three quarters of the reduction available from improving on one blank. This comparison assumes sufficient detector area, identical background response and no readout penalty for the additional apertures. With exchangeable correlation ρ in blank errors at fixed marginal variance, replace 1/m by [1+(m−1)ρ]/m for that error component. A spatially coherent residual background can persist across all blanks. Test this by predicting a held-out blank aperture from the others and recording bias and covariance by wavelength and field position.

To reproduce, use the earlier right-bin probability with D = 2. Because the source and background rates are both one, the difference between the two predicted mean count differences per second is four times the difference in right-bin probabilities.

```python
delta = 4 * (right_probability(2, .25, -.025) - right_probability(2, 0, .025))
for blanks in (1, 2, 4, 8, float("inf")):
    time = (norm.ppf(.95) + norm.ppf(.80))**2 * (4 + 2 / blanks) / delta**2
    print(blanks, round(time))
```

## Background transfer tolerance

Use the parallel-blank approximation and let the residual differential background rate lie in [−u,+u] after applying the blank correction. The worst null can move upward by u in the count-difference rate and the worst alternative can move downward by u. Their separation falls from Δ to Δ−2u. The normal approximation then replaces Δ in the previous expression with Δ−2u, while the blank noise contribution uses the correlated variance multiplier. If the bounded sets overlap, more exposure cannot resolve the hypotheses uniformly using this statistic.

| Blanks per aperture | Correlation between blank errors | Live time, u = 0 | Live time, u = 0.002 e⁻/s | Live time, u = 0.005 e⁻/s |
|---:|---:|---:|---:|---:|
| 4 | 0 | 1297 s | 1371 s | 1495 s |
| 4 | 0.10 | 1341 s | 1417 s | 1544 s |
| 4 | 0.20 | 1384 s | 1463 s | 1594 s |
| 8 | 0.20 | 1326 s | 1402 s | 1528 s |

Use 1352 s as an illustrative elapsed target inherited from the earlier perfectly matched lower-resolution scenario. With four uncorrelated blanks, meeting that target leaves a residual differential background budget of approximately 0.0015 e⁻/s before overhead. The same number of blanks with correlation 0.20 exceeds the time target even at zero residual bias. The 1352 s benchmark itself assumes a known symmetric background. Measure the uncertainty and elapsed cost of background prediction for both optical arms in a direct comparison.

Estimate the **differential** residual across both science apertures. Compare this residual across held-out positions and sessions against the budget. The tabulated correlations are sensitivity scenarios for a fixed per-blank variance, without correlation between science noise and blank estimates.

```python
z = norm.ppf(.95) + norm.ppf(.80)
for blanks, correlation in ((4, 0), (4, .10), (4, .20), (8, .20)):
    noise = 4 + 2 * (1 + (blanks - 1) * correlation) / blanks
    print(blanks, correlation,
          *(round(z**2 * noise / (delta - 2 * u)**2) for u in (0, .002, .005)))
print((delta - z * (4.5 / 1352)**.5) / 2)
```

## Read noise when swapping detector positions

An ABBA block exchanges the inputs between detector positions to cancel a detector-fixed background offset. Compare four equal subexposures against one fixed-position exposure. Assume that each exposure reads four independent aperture-bin values with common RMS read noise r. The variance from L exposures is 2(S+B)T + 4Lr². Use the same normal approximation and the worst-case mean gap T(Δ−2u), with u the residual differential background bound. Solve the resulting quadratic for live time.

| Read RMS per aperture-bin value | Fixed routing, u = 0.002 e⁻/s | ABBA, u = 0 | Maximum extra ABBA overhead |
|---:|---:|---:|---:|
| 0 e⁻ | 1219 s | 1153 s | 66 s |
| 3 e⁻ | 1228 s | 1188 s | 40 s |
| 6 e⁻ | 1254 s | 1283 s | −29 s |
| 12 e⁻ | 1349 s | 1575 s | −226 s |

Hold D = 2, S = B = 1 e⁻/s and the wavelength drift bound of 0.025 line SD fixed. Assume the ABBA block removes all residual differential background bias. At read RMS 3 e⁻ it can absorb roughly 40 s of additional elapsed overhead. At 6 e⁻ it loses even before adding transition time. If ABBA leaves the differential bias unchanged, it takes about 1254 s at 3 e⁻, exceeding fixed routing by 26 s before overhead. The read noise here is for the extracted bin value including all contributing detector pixels. For correlated read noise substitute the variance of the signed sum from its measured covariance.

```python
from math import sqrt

def live_time(read_rms, reads, residual):
    square_gap = (delta - 2 * residual)**2
    linear = 4 * z**2
    constant = 4 * reads * read_rms**2 * z**2
    return (linear + sqrt(linear**2 + 4 * square_gap * constant)) / (2 * square_gap)

for read_rms in (0, 3, 6, 12):
    fixed = live_time(read_rms, 1, .002)
    exchanged = live_time(read_rms, 4, 0)
    print(read_rms, round(fixed), round(exchanged), round(fixed - exchanged))
```

## Differential detector response can imitate line contrast

Let the target's residual right and left conversion gains differ from nominal by +g and −g respectively, while the reference gains are aligned. If the total target rate is R, the right-minus-left rate acquires a term Rg. This identity holds for any mix of the two bins as long as their gain errors are opposite and conversion is locally linear. For nonlinear response or different pixel illumination, measure the equivalent rate error over the operating range. A flat calibration at one signal level only estimates one point of that response.

For the four-independent-blank example, let R = 2 e⁻/s and assume the contribution from this term can vary over ±R|g| between allowed null and alternative conditions. Use the existing residual-background calculation with u = R|g|, holding the random-noise variance fixed as a small-error approximation.

| Magnitude of antisymmetric fractional gain error | Equivalent differential rate bound | Approximate exposure |
|---:|---:|---:|
| 0 | 0 | 1297 s |
| 0.075% | 0.0015 e⁻/s | 1352 s |
| 0.20% | 0.0040 e⁻/s | 1452 s |
| 0.50% | 0.0100 e⁻/s | 1740 s |

A 0.075% error in each bin in opposite directions corresponds to a 0.15% difference between bin gains. It uses essentially the full residual budget for the illustrative 1352 s target. Assigning the whole budget to detector response leaves zero allowance for residual background or additional timing overhead. If both apertures have response errors, compute the difference of their signed errors with its uncertainty.

Measure dark-subtracted response in both detector positions at several illuminated count levels spanning the pilot. Use the same spectrum, aperture and gain setting as the comparison, and hold out illumination levels when checking a fitted nonlinearity correction. Estimate the signed rate error for balanced and shifted mixtures. Feed the residual after calibration into the count forecast instead of using a generic full-range linearity specification.

```python
for gain_error in (0., .00075, .002, .005):
    rate_bound = 2 * gain_error
    time = z**2 * 4.5 / (delta - 2 * rate_bound)**2
    print(gain_error, rate_bound, round(time))
```

## Spectral channel leakage

Suppose each detected event has independent probability ε of being assigned to the other wavelength bin after the ideal split. The recorded right rate fraction becomes q = ε + (1−2ε)p. Photon totals are conserved. This model applies to photon redistribution or randomized classification. Electronic coupling between simultaneous pixel readouts instead calls for a separate signal and covariance model.

Use the fixed-time Skellam comparison with D = 2, two total events per second per aperture, a residual shift bound of 0.025 line SD and the original contrast. The symmetric leakage leaves the aligned reference fraction at one half and shrinks both the contrast and the response to calibration drift.

| Misclassification probability ε | First passing live time | Increase over no leakage |
|---:|---:|---:|
| 0% | 1160 s | — |
| 2.5% | 1280 s | 10% |
| 5% | 1431 s | 23% |
| 10% | 1806 s | 56% |

The normal approximation predicts a time multiplier of 1/(1−2ε)². This gives a screening estimate before running the exact count test. If the two leakage probabilities differ, use q = εₗᵣ + (1−εₗᵣ−εᵣₗ)p. Even with p = 0.5 the bin difference can move. A difference of that directional asymmetry between apertures can consume the differential bias budget, in addition to the loss of contrast.

Acquire each spectral source alone at each position to estimate empirical response columns. A measurement of the actual line wings and optical blur is part of each column. To attribute an extra leakage term, compare with a separately characterized direct extraction or a narrower wavelength reference. Use the measured response directly when predicting held-out mixtures. Avoid applying the same optical blur both in the templates and as an additional leakage correction.

```python
seconds = np.arange(1, 2001)
for leakage in (0., .025, .05, .10):
    def redistributed_counts(contrast, offset):
        p = right_probability(2, contrast, offset)
        q = leakage + (1 - 2 * leakage) * p
        return skellam(2 * seconds * (q + .5), 2 * seconds * (1.5 - q))

    threshold = redistributed_counts(0, .025).isf(.05) + 1
    power = redistributed_counts(.25, -.025).sf(threshold - 1)
    first = np.flatnonzero(power >= .8)[0]
    print(leakage, seconds[first])
```

## Joint operating budget

Apply the leakage fraction ε only to the nominal spectral response. Let u bound additional residual differential background and gain error **after** leakage. In the four-blank normal approximation the worst-case rate gap is (1−2ε)Δ − 2u. Add the measured overhead h to the resulting live time. This model assumes small gain errors, independent blanks, negligible read noise and unchanged total source and background rates. If templates already include leakage, use their measured gap directly.

| Leakage | Residual rate bound | Overhead | Live time | Elapsed time |
|---:|---:|---:|---:|---:|
| 0% | 0 | 0 s | 1297 s | 1297 s |
| 1% | 0.0005 e⁻/s | 20 s | 1370 s | 1390 s |
| 2.5% | 0.0010 e⁻/s | 20 s | 1480 s | 1500 s |
| 5% | 0.0020 e⁻/s | 40 s | 1704 s | 1744 s |

With the illustrative 1352 s elapsed budget and no additional rate error, maximum leakage is about 1.02%, 0.65% or 0.28% at overheads of 0, 20 or 40 s, respectively. In the second row, each of the three penalties by itself would fit the available headroom. Together they exceed it by about 38 s. Evaluate measured operating conditions jointly in both optical arms. The reference budget assumes a known symmetric background and therefore serves as a target for this scenario.

```python
for leakage, residual, overhead in (
    (0., 0., 0), (.01, .0005, 20), (.025, .001, 20), (.05, .002, 40)
):
    gap = (1 - 2 * leakage) * delta - 2 * residual
    live = z**2 * 4.5 / gap**2
    print(round(live), round(live + overhead))

for overhead in (0, 20, 40):
    maximum = (delta - z * (4.5 / (1352 - overhead))**.5) / (2 * delta)
    print(overhead, f"{maximum:.2%}")
```

## Background dilution can mimic a contrast difference

With symmetric background and aligned wavelengths, let f be the source fraction of all detections in an aperture. Its right-bin fraction is 0.5 + fc g/2, where c is intrinsic source contrast and g = 2Φ(D/2)−1. Equal intrinsic contrasts can produce different right-bin probabilities if the source fractions differ. Equal detected totals alone do not control this effect.

Take both intrinsic contrasts to be 0.25, with D = 2 and a reference source fraction of 0.5. Use the same fixed-count thresholds as the balanced null calculation. The table gives false alarms for the claim that the target intrinsic contrast is larger.

| Detections per aperture | Target source fraction 0.5 | Target source fraction 0.6 | Target source fraction 0.7 |
|---:|---:|---:|---:|
| 400 | 4.8% | 7.7% | 11.8% |
| 1600 | 4.6% | 11.5% | 23.6% |
| 6400 | 4.9% | 24.5% | 61.0% |

A control with both contrasts at zero cannot reveal this bias since f then drops out. Add a matched nonzero-contrast pair with deliberately different background fractions to the bench. For known source fractions use the forward model to estimate c in each aperture. Fit or propagate the uncertainty in background fraction from the independent blank measurement. As the source fraction approaches zero the contrast becomes weakly identified and an interval or abstention should reflect that.

```python
gain = 2 * norm.cdf(1) - 1
q = .5 + .5 * .25 * gain / 2
for n, threshold in ((400, 24), (1600, 48), (6400, 94)):
    counts = np.arange(n + 1)
    reference = binom.pmf(counts, n, q)
    probabilities = []
    for fraction in (.5, .6, .7):
        p = .5 + fraction * .25 * gain / 2
        probabilities.append(reference @ binom.sf(counts + threshold - 1, n, p))
    print(n, *(f"{value:.1%}" for value in probabilities))
```

## Precision after correcting for background dilution

Estimate source contrast as 2(p̂−0.5)/(f̂g). In this screening forecast, the count fraction p̂ and an unbiased estimate of source fraction f̂ are independent, with source-fraction SD s. First-order propagation gives

    Var(ĉ) ≈ 4p(1−p)/(N f²g²) + c²s²/f².

For two independent apertures, add their variances. Use true source fractions 0.5 and 0.6, D = 2, reference contrast 0.25 and target contrast 0.50 under the alternative. Set the one-sided threshold with the null contrast of 0.25 in both regions. Assume the same s in both apertures. The forecast uses the alternative variance for power.

| Detections per aperture | Source-fraction SD | Approximate null contrast-difference SD | Approximate power |
|---:|---:|---:|---:|
| 1600 | 0 | 0.0949 | 84.0% |
| 1600 | 0.02 | 0.0958 | 83.1% |
| 1600 | 0.05 | 0.1003 | 78.8% |
| 1600 | 0.10 | 0.1151 | 67.3% |
| 6400 | 0 | 0.0475 | >99.9% |
| 6400 | 0.02 | 0.0492 | >99.9% |
| 6400 | 0.05 | 0.0575 | 98.9% |
| 6400 | 0.10 | 0.0806 | 86.2% |

At 1600 detections, the 80% target is met in the example with two percentage points of uncertainty in each source fraction. Five percentage points push it below target. The threshold is based on a specific null and a first-order variance. A production analysis should fit jointly or propagate the joint covariance when f̂ itself uses the science counts. Test coverage near small f and include uncertainty in the blank-transfer model. A biased estimate of f introduces a separate systematic term through the denominator.

```python
for n in (1600, 6400):
    for fraction_sd in (0., .02, .05, .10):
        def contrast_variance(contrast, fraction):
            p = .5 + fraction * contrast * gain / 2
            return 4 * p * (1 - p) / (n * fraction**2 * gain**2) + (
                contrast * fraction_sd / fraction
            )**2

        reference_variance = contrast_variance(.25, .5)
        null_sd = (reference_variance + contrast_variance(.25, .6))**.5
        alternative_sd = (reference_variance + contrast_variance(.50, .6))**.5
        power = norm.sf((norm.ppf(.95) * null_sd - .25) / alternative_sd)
        print(n, fraction_sd, f"{null_sd:.4f}", f"{power:.3%}")
```

## Background exposure required for a source-fraction estimate

Estimate the source fraction as f̂ = 1 − B̂/R̂, where R is the total science-aperture rate and B is the matched blank rate. With independent Poisson exposures of duration Tₛ and Tᵦ, respectively, first-order propagation gives

    Var(f̂) ≈ B/(R² Tᵦ) + B²/(R³ Tₛ).

The second term is the total-rate measurement uncertainty. Even an arbitrarily long blank exposure cannot bring the total variance below that term at fixed science live time.

For a science rate of 2 e⁻/s and 800 s of science exposure, the nominal science aperture yields 1600 electrons. The following table compares two illustrative background rates. Blank seconds are equivalent live seconds per science aperture and values are rounded upward.

| Blank rate | Target source-fraction SD | Blank exposure if R is exact | Blank exposure with R estimated from science |
|---:|---:|---:|---:|
| 1.0 e⁻/s | 0.02 | 625 s | 1026 s |
| 0.8 e⁻/s | 0.02 | 500 s | 667 s |
| 1.0 e⁻/s | 0.05 | 100 s | 107 s |
| 0.8 e⁻/s | 0.05 | 80 s | 84 s |

With one matched blank observed during the same 800 s, the noisier case falls short of a two-percentage-point SD target. Two independent concurrent blank apertures offer 1600 equivalent blank seconds and clear the statistical requirement. Confirm the equivalence of the blank and science backgrounds before interpreting that precision as accuracy. Correlated apertures, calibration errors or read noise reduce the benefit. The result budgets total background uncertainty, which differs from the earlier differential spectral-background budget.

```python
from math import ceil

total_rate, science_seconds = 2., 800
for precision in (.02, .05):
    for blank_rate in (1., .8):
        blank_term = blank_rate / total_rate**2
        science_term = blank_rate**2 / (total_rate**3 * science_seconds)
        known_rate = blank_term / precision**2
        measured_rate = blank_term / (precision**2 - science_term)
        print(blank_rate, precision, ceil(known_rate), ceil(measured_rate))
```

## Split a fixed elapsed budget between science and blank

When the blank needs a separate acquisition, let a be the fraction of total exposure time allocated to it. Substitute Tᵦ = aT and Tₛ = (1−a)T into the source-fraction variance. Substitute N = RTₛ into the contrast variance. Optimize the resulting power, using the null variance to set the threshold and the alternative variance to score detection.

Use total rate R = 2 e⁻/s in both apertures, source fractions 0.5 and 0.6, and the same contrasts as in the corrected dilution example. The two apertures are measured concurrently within each acquisition. The calculation uses stable symmetric background, independent Poisson science and blank captures and the first-order covariance model. At fixed science parameters, the bin fraction and total count have zero first-order covariance. Switching overhead is omitted.

| Total exposure | Optimal blank share | Approximate power | Power for equal science and blank time |
|---:|---:|---:|---:|
| 800 s | 11.7% | 75.0% | 57.9% |
| 1200 s | 12.2% | 88.1% | 73.0% |
| 1600 s | 12.5% | 94.6% | 83.1% |

At 1200 s the selected allocation is about 146 s for the blank and 1054 s for science. The science noise in this example makes it preferable to tolerate more uncertainty in the source fraction than to aim for the separate 0.02 SD target. A blank also used to remove spectral asymmetry may require additional counts. Optimize again using the complete measurement model and any measured overhead.

```python
from scipy.optimize import minimize_scalar

def variance(contrast, fraction, blank_share, total_seconds):
    rate = 2.
    background = rate * (1 - fraction)
    science = (1 - blank_share) * total_seconds
    blank = blank_share * total_seconds
    p = .5 + fraction * contrast * gain / 2
    fraction_variance = background / (rate**2 * blank) + (
        background**2 / (rate**3 * science)
    )
    return 4 * p * (1 - p) / (rate * science * fraction**2 * gain**2) + (
        (contrast / fraction)**2 * fraction_variance
    )

def allocated_power(blank_share, total_seconds):
    reference = variance(.25, .5, blank_share, total_seconds)
    null_sd = (reference + variance(.25, .6, blank_share, total_seconds))**.5
    alternative_sd = (reference + variance(.50, .6, blank_share, total_seconds))**.5
    return norm.sf((norm.ppf(.95) * null_sd - .25) / alternative_sd)

for total_seconds in (800, 1200, 1600):
    allocation = minimize_scalar(
        lambda a: -allocated_power(a, total_seconds),
        bounds=(.0001, .9999), method="bounded",
    ).x
    print(total_seconds, f"{allocation:.1%}",
          f"{allocated_power(allocation, total_seconds):.1%}",
          f"{allocated_power(.5, total_seconds):.1%}")
```

## Split time when blank data must also correct spectral asymmetry

When the background difference between the two bins must be estimated, use the signed difference after blank subtraction as the numerator and the total source rate after blank subtraction as the denominator. The estimator is ĉ = (science difference − blank difference)/(g × estimated source rate). Joint propagation must include the covariance between each sum and difference.

For a symmetric true background, write k = cg, R = S+B and let Tₛ and Tᵦ be the science and blank times. Independent Poisson bins give the following first-order variance:

    Var(ĉ) ≈ [(R(1+k²)−2Sk²)/Tₛ + B(1+k²)/Tᵦ] / (gS)².

The science covariance contributes the −2Sk² term. Unlike the fraction-only calculation, the blank adds variance to the numerator even at c = 0. Keep the prior scenario and optimize with this variance under the null and alternative.

| Total exposure | Optimal blank share | Approximate power | Power with 12.2% blank time |
|---:|---:|---:|---:|
| 800 s | 40.7% | 46.4% | 32.0% |
| 1200 s | 40.8% | 60.2% | 41.8% |
| 1600 s | 40.9% | 71.0% | 50.5% |

A sequential blank that must correct the spectral asymmetry changes the optimal exposure split substantially. None of these three time budgets reaches 80% in the example. Concurrent blank apertures or a separately verified stable asymmetry calibration can change the result. The estimate assumes matched blank response and first-order propagation at positive source rates.

```python
def variance(contrast, fraction, blank_share, total_seconds):
    rate = 2.
    source = rate * fraction
    background = rate - source
    k = contrast * gain
    science_term = (rate * (1 + k**2) - 2 * source * k**2) / (1 - blank_share)
    blank_term = background * (1 + k**2) / blank_share
    return (science_term + blank_term) / (total_seconds * (gain * source)**2)

for total_seconds in (800, 1200, 1600):
    allocation = minimize_scalar(
        lambda a: -allocated_power(a, total_seconds),
        bounds=(.0001, .9999), method="bounded",
    ).x
    print(total_seconds, f"{allocation:.1%}",
          f"{allocated_power(allocation, total_seconds):.1%}",
          f"{allocated_power(.122, total_seconds):.1%}")
```

## Does extra time always preserve the first passing result?

An exploratory review of the fixed-exposure calculation found a discrete threshold effect. Scan the same integer grid from 1 through 1500 seconds and recompute the smallest eligible integer threshold at each second. Keep the 0.025 line SD drift bound, symmetric background and equal aperture rates.

| Separation and rate | First pass | Next second | Later seconds below target | First second passing through 1500 s |
|---|---:|---:|---:|---:|
| D = 1, 10 events/s | 1352 s | 79.900% | 2 | 1355 s |
| D = 2, 2 events/s | 1160 s | 80.085% | 0 | 1160 s |

At 1352 s the first arm requires a count difference of 390 and has 80.012% power. At 1353 s the threshold increases to 391 to keep false alarms at or below 5%. Its power falls below target. Both first-crossing times in the original table remain correct. For a schedule subject to exposure jitter, evaluate every admissible duration in the timing window. The suffix check only covers the tested grid. Extrapolation beyond 1500 seconds requires a new calculation.

Run this block after defining the original right-bin probability. A separate review using convolution of count distributions confirmed the first crossings and the dip at 1353 s.

```python
import numpy as np
from scipy.stats import skellam

seconds = np.arange(1, 1501)
for separation, rate in ((1, 10), (2, 2)):
    def distribution(contrast, shift):
        p = right_probability(separation, contrast, shift)
        return skellam(rate * seconds * (p + .5), rate * seconds * (1.5 - p))

    null = distribution(0, .025)
    threshold = null.isf(.05) + 1
    assert np.all(null.sf(threshold - 1) <= .05)
    assert np.all(null.sf(threshold - 2) > .05)
    power = distribution(.25, -.025).sf(threshold - 1)
    first = np.flatnonzero(power >= .8)[0]
    sustained = np.flatnonzero(np.minimum.accumulate(power[::-1])[::-1] >= .8)[0]
    print(separation, seconds[first], f"{power[first+1]:.3%}",
          np.count_nonzero(power[first:] < .8), seconds[sustained])
```

## Value of measuring actual exposure duration

The integer-threshold dip motivates a timing control. Suppose the instrument delivers any integer duration within w seconds of the scheduled duration, and both apertures see the same live interval. The rates, line shapes and calibration bounds are those of the fixed-time study. With accurate exposure metadata, a prespecified rule can choose a count threshold for each measured duration. Without it, one threshold must work across the entire window. The calculation assumes duration is independent of observed counts. A stopping time chosen from photon arrivals requires another model.

For each second compute the smallest threshold allowed by the worst null and the largest allowed by the worst alternative. Known duration requires those intervals to be nonempty at every second in the window. A fixed threshold requires their intersection to be nonempty. Search all complete windows within 1–1800 s.

| D | Timing tolerance | Earliest schedule with measured duration | Earliest schedule with fixed threshold | Fixed threshold |
|---:|---:|---:|---:|---:|
| 1 | ±0 s | 1352 s | 1352 s | 390 |
| 1 | ±5 s | 1360 s | 1372 s | 395 |
| 1 | ±30 s | 1385 s | 1456 s | 415 |
| 2 | ±0 s | 1160 s | 1160 s | 127 |
| 2 | ±5 s | 1165 s | 1172 s | 128 |
| 2 | ±30 s | 1190 s | 1235 s | 133 |

At ±30 s, recording actual live time saves 71 scheduled seconds in the first case and 45 in the second. These are exploratory timing scenarios. Measure live-time variation on the bench before assigning an operational budget. Retain the requested duration, measured integration time and wall time separately.

Independent review with convolution of Poisson count distributions reproduced all four earliest ±30 s schedules. With a fixed threshold per window, the minimum powers at the first qualifying schedules were 0.800388 and 0.800424. Later windows can fail again when the threshold changes.

Run after defining right_probability in the first reproduction. The assertions check both sides of each integer boundary. In particular, the alternative quantile itself is the largest permitted rejection threshold for these cases.

```python
from numpy.lib.stride_tricks import sliding_window_view
from scipy.stats import skellam

seconds = np.arange(1, 1801)
for separation, rate in ((1, 10), (2, 2)):
    def timed_counts(contrast, offset):
        p = right_probability(separation, contrast, offset)
        return skellam(seconds * rate * (p + .5), seconds * rate * (1.5 - p))

    null = timed_counts(0, .025)
    alternative = timed_counts(.25, -.025)
    lower = null.isf(.05) + 1
    upper = alternative.isf(.80)
    assert np.all(null.sf(lower - 1) <= .05) and np.all(null.sf(lower - 2) > .05)
    assert np.all(alternative.sf(upper - 1) >= .80) and np.all(alternative.sf(upper) < .80)
    for tolerance in (0, 5, 30):
        width = 2 * tolerance + 1
        measured = sliding_window_view(lower <= upper, width).all(axis=1)
        fixed = sliding_window_view(lower, width).max(axis=1)
        feasible = fixed <= sliding_window_view(upper, width).min(axis=1)
        first_measured = np.flatnonzero(measured)[0]
        first_fixed = np.flatnonzero(feasible)[0]
        print(separation, tolerance, seconds[first_measured + tolerance],
              seconds[first_fixed + tolerance], int(fixed[first_fixed]))
```

## Finite precision of exposure metadata

Keep the ±30 s scheduling window. Assume the measured integer time m differs from the true integer live time by at most e seconds. For each possible m intersect [m−e,m+e] with the scheduled window and require a common threshold across the intersection. This lets the analysis choose a threshold using only the reported time and schedule. The calculation covers all allowed readings, including readings just outside the schedule window.

| Maximum timing error e | Earliest schedule at D = 1 | Earliest schedule at D = 2 |
|---:|---:|---:|
| 0 s | 1385 s | 1190 s |
| 1 s | 1388 s | 1197 s |
| 2 s | 1391 s | 1197 s |
| 5 s | 1400 s | 1205 s |
| 10 s | 1412 s | 1212 s |
| 15 s | 1423 s | 1220 s |
| 30 s | 1456 s | 1235 s |

At e = 5 s the earlier savings of 71 and 45 s shrink to 56 and 30 s relative to a fixed threshold. These illustrative bounds require a clock error limit established independently of the observed photon counts. If only a timestamp resolution is available, the bound is unknown until shutter timing and reporting bias have been measured.

To reproduce, append the following block inside the preceding outer loop after calculating lower and upper. An infeasible individual second rules out a window even with exact timing.

```python
    for error in (0, 1, 2, 5, 10, 15, 30):
        for start in range(len(seconds) - 60):
            end = start + 61
            if np.any(lower[start:end] > upper[start:end]):
                continue
            feasible = True
            for reported in range(start - error, end + error):
                possible = slice(max(start, reported - error), min(end, reported + error + 1))
                if lower[possible].max() > upper[possible].min():
                    feasible = False
                    break
            if feasible:
                print(separation, error, seconds[start + 30])
                break
```
