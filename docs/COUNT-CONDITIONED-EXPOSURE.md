# Can measured counts replace a timing-dependent threshold?

In the [timing study](SPECTRAL-PAIR-FORECAST.md#value-of-measuring-actual-exposure-duration), an uncertain integration time makes a single fixed count-difference threshold conservative. A third option is to use the observed photon total to choose the threshold. This exploratory calculation tests that rule with the same two independent Poisson apertures, an aligned reference, a symmetric background contributing half the detections and a common live duration independent of arrivals.

## Decision rule

Let X be target-right plus reference-left counts and Y the two remaining counts. Their sum N includes all detections in both apertures. Given N, X is binomial with success probability q = (p + 0.5)/2 when both apertures have the same total rate. Here p is the target right-bin probability in the [paired model](SPECTRAL-PAIR-FORECAST.md#model-and-test). Conditioning on N removes the shared rate and duration from the null threshold. Planning time still requires a rate forecast.

Use the worst null shift +0.025 line SD at contrast zero. For each N choose the smallest integer k with probability of X ≥ k at most 5%. An empty observation cannot trigger detection. For contrast 0.25 and the worst alternative shift −0.025, average each conditional probability of rejection over the Poisson total with mean twice the per-aperture rate times the duration. This differs from fixing 1600 detections separately in each aperture.

## Results

For every integer schedule with a complete ±30 s window in 1–1800 s, require at least 80% power at every duration. The first two columns of schedules use the original Skellam method. The last uses only N to choose the threshold.

| Line separation and per-aperture rate | Actual duration known | Fixed threshold for the window | Threshold from observed total |
|---|---:|---:|---:|
| D = 1, 10 events/s | 1385 s | 1456 s | 1388 s |
| D = 2, 2 events/s | 1190 s | 1235 s | 1197 s |

With exact integer counts, the new rule saves 68 s and 38 s against a fixed threshold. It costs 3 s and 7 s relative to perfect timing. At the earliest passing live durations of 1358 s and 1167 s the new rule has power 0.800070 and 0.800194. One second earlier, power is 0.799813 and 0.799893.

The 5% bound holds conditional on each total under the assumed null. If the two apertures have different source fractions, rates or durations, their relative contribution to X can change. Analog read noise, clipping, dead time or background-subtracted values also change the count model. Validate the event recording process and the aperture ratio before transferring this rule. The method retains time metadata for diagnostics.

Independent review using a binomial recurrence and Poisson summation around the mode confirmed both earliest schedules. At the two earliest passing live durations the null rejection rates were 4.938% and 4.851%, respectively.

## Reproduction

Run with NumPy and SciPy. Each tail omitted from the Poisson sum has probability at most 10⁻¹³. The integer threshold checks cover every count in the retained range.

```python
import numpy as np
from numpy.lib.stride_tricks import sliding_window_view
from scipy.stats import binom, norm, poisson

for separation, rate in ((1, 10), (2, 2)):
    def pooled_probability(contrast, shift):
        half = separation / 2
        p = .25 + .25 * ((1 + contrast) * norm.cdf(half + shift)
                         + (1 - contrast) * norm.cdf(-half + shift))
        return (p + .5) / 2

    totals = np.arange(int(poisson.isf(1e-13, 2 * rate * 1800)) + 1)
    null = pooled_probability(0, .025)
    alternative = pooled_probability(.25, -.025)
    k = binom.isf(.05, totals, null) + 1
    assert np.all(binom.sf(k - 1, totals, null) <= .05)
    assert np.all(binom.sf(k - 2, totals, null) > .05)
    power = binom.sf(k - 1, totals, alternative)

    def averaged(seconds):
        mean = 2 * rate * seconds
        first = int(poisson.ppf(1e-13, mean))
        last = int(poisson.isf(1e-13, mean))
        band = slice(first, last + 1)
        return np.sum(poisson.pmf(totals[band], mean) * power[band])

    values = np.array([averaged(t) for t in range(1, 1801)])
    first = np.flatnonzero(values >= .80)[0]
    starts = np.flatnonzero(sliding_window_view(values, 61).min(axis=1) >= .80)
    print(separation, first + 1, values[first-1:first+1], starts[0] + 31)
```

## When the two apertures have unequal rates

Keep the same combined expected rate and change the target share f of that rate. Preserve the 50% source fraction in each aperture. These are two distinct fractions. For a known aligned reference, the pooled bin probability becomes q = 0.5 + f(p−0.5). The original threshold assumes f = 0.5. Compare this with an oracle threshold using the actual expected share, at the exact live durations of 1358 and 1167 seconds from the previous calculation.

| D | Target share | Original false alarms | Original power | Oracle false alarms | Oracle power |
|---:|---:|---:|---:|---:|---:|
| 1 | 40% | 3.62% | 57.86% | 4.94% | 63.43% |
| 1 | 50% | 4.94% | 80.01% | 4.94% | 80.01% |
| 1 | 60% | 6.60% | 93.13% | 4.94% | 91.00% |
| 2 | 40% | 4.45% | 61.81% | 4.85% | 63.37% |
| 2 | 50% | 4.85% | 80.02% | 4.85% | 80.02% |
| 2 | 60% | 5.28% | 91.69% | 4.85% | 91.04% |

In the brighter-target cases, applying the equal-rate threshold breaks the 5% bound. When the target is fainter, even exact knowledge of the expected share leaves power below 64%. Record separate counts per aperture and check the range of rate ratios in the pilot. An estimate of f made from the same counts is statistically dependent on the observation and needs its own calibration.

Append this block to the previous Python example at top level. It holds the combined Poisson mean fixed within each arm and integrates over the total count.

```python
for separation, rate, live in ((1, 10, 1358), (2, 2, 1167)):
    mean = 2 * rate * live
    totals = np.arange(int(poisson.ppf(1e-13, mean)), int(poisson.isf(1e-13, mean)) + 1)
    weights = poisson.pmf(totals, mean)
    null_half = pooled_probability(0, .025)
    alt_half = pooled_probability(.25, -.025)
    original = binom.isf(.05, totals, null_half)
    for share in (.4, .5, .6):
        null = .5 + 2 * share * (null_half - .5)
        alternative = .5 + 2 * share * (alt_half - .5)
        oracle = binom.isf(.05, totals, null)
        rates = [weights @ binom.sf(cut, totals, p)
                 for cut in (original, oracle) for p in (null, alternative)]
        print(separation, share, *(f"{value:.2%}" for value in rates))
```

## Condition on both recorded totals

Keep the target and reference detection counts separately. Given observed totals nₜ and nᵣ, the target-right and reference-left counts are independent binomials with parameters (nₜ, p) and (nᵣ, 0.5). The sum X has their convolution as its conditional distribution. This removes the unknown ratio of aperture rates from threshold selection. It still assumes the aligned reference has a right-bin probability of exactly 0.5, the same source fraction in both apertures and independent photon arrivals.

The table evaluates representative recorded totals near the expectations in the previous example. Each row is conditional on the displayed counts. For each pair choose the smallest integer k such that Pr(X ≥ k) ≤ 0.05 at the worst null shift. Power uses the opposite shift. Treat a missing aperture as unavailable for a paired comparison.

| D | Target total | Reference total | k | False alarms | Power |
|---:|---:|---:|---:|---:|---:|
| 1 | 10864 | 16296 | 13764 | 4.98% | 63.59% |
| 1 | 13580 | 13580 | 13776 | 4.97% | 80.11% |
| 1 | 16296 | 10864 | 13788 | 4.97% | 91.05% |
| 2 | 1867 | 2801 | 2397 | 4.80% | 63.20% |
| 2 | 2334 | 2334 | 2398 | 4.92% | 80.25% |
| 2 | 2801 | 1867 | 2400 | 4.75% | 90.90% |

Each conditional false-alarm probability satisfies the bound. Applying this same rule across all possible count pairs preserves that bound after averaging over their distribution. Power still falls sharply for a faint target. This conditional calculation does not establish an 80% power guarantee over random totals. The reference distribution here is specified in advance. When the baseline contrast itself is unknown, it must be estimated or eliminated in a separate two-sample model.

```python
import numpy as np
from scipy.signal import fftconvolve
from scipy.stats import binom, norm

for separation, total in ((1, 27160), (2, 4668)):
    def probability(contrast, offset):
        half = separation / 2
        return .25 + .25 * ((1 + contrast) * norm.cdf(half + offset)
                            + (1 - contrast) * norm.cdf(-half + offset))

    for share in (.4, .5, .6):
        target = round(total * share)
        reference = total - target
        counts = np.arange(reference + 1)
        mass = binom.pmf(counts, reference, .5)

        def tail(p):
            target_mass = binom.pmf(np.arange(target + 1), target, p)
            return np.cumsum(fftconvolve(target_mass, mass)[::-1])[::-1]

        null_p = probability(0, .025)
        null = tail(null_p)
        k = np.flatnonzero(null <= .05)[0]
        for threshold in (k - 1, k):
            direct = mass @ binom.sf(threshold - counts - 1, target, null_p)
            assert abs(direct - null[threshold]) < 1e-10
        assert null[k] <= .05 < null[k - 1]
        power = tail(probability(.25, -.025))[k]
        print(separation, target, reference, k, f"{null[k]:.2%}", f"{power:.2%}")
```

## Two unknown spectra

A two-sample control can test equality of **detected spectral fractions** without a known reference fraction. Condition on each aperture total and the combined number of right-bin counts. Under equal right-bin probabilities and independent binomial observations, each allocation of those right-bin labels among detections is equally likely. The target right count has a hypergeometric distribution. Use the one-sided Fisher exact test for an excess in the target at level 0.05.

This model permits different total counts. The numerical examples below use equal aperture totals for comparison with F020. Both lines have separation D = 2 and zero shift. For the detection case the reference has zero contrast and the target has contrast 0.25, with 50% source in both apertures. For the dilution control both contrasts equal 0.25 but the target has 60% source and the reference 50%.

| Counts per aperture | Equal observed fractions 0.50 | Equal observed fractions 0.55 | Detection case | Dilution control |
|---:|---:|---:|---:|---:|
| 400 | 4.16% | 4.14% | 29.94% | 6.77% |
| 1600 | 4.65% | 4.57% | 76.91% | 11.47% |
| 6400 | 4.74% | 4.83% | 99.93% | 24.50% |

Every cell reports the probability of rejecting equality of the observed fractions. In the last column that equality is genuinely false. Interpreting a rejection as a difference in intrinsic source composition would be wrong. The distinction matters for a galactic fingerprint. Record the observed spectral difference as an OBS feature. Require a calibrated background and response model before interpreting a source contrast.

Independent summation using probability ratios from the hypergeometric mode reproduced the detection and dilution results at 1600 and 6400 counts. The maximum conditional rejection probability under equal observed fractions across all combined counts was 0.0499974 and 0.0499995 respectively. Keep the target orientation fixed before observing the counts.

To reproduce, build the minimum rejecting target count for every possible combined count. Check that the cutoffs are monotone and that both neighbouring tail probabilities bracket the chosen level. Given each possible target count, sum over all reference counts that would trigger rejection. The final sum averages those conditional probabilities under the target binomial distribution.

```python
import numpy as np
from scipy.stats import binom, hypergeom, norm

gain = 2 * norm.cdf(1) - 1
right = .5 + .25 * gain / 4
diluted = .5 + .6 * .25 * gain / 2
for n in (400, 1600, 6400):
    combined = np.arange(2*n + 1)
    null = hypergeom(2*n, combined, n)
    cutoff = null.isf(.05) + 1
    assert np.all(np.diff(cutoff) >= 0)
    assert np.all(null.sf(cutoff - 1) <= .05)
    assert np.all(null.sf(cutoff - 2) > .05)
    target = np.arange(n + 1)
    last_reference = np.searchsorted(cutoff, target, side="right") - 1 - target
    for p, q in ((.5, .5), (.55, .55), (right, .5), (diluted, right)):
        rejection = binom.pmf(target, n, p) @ binom.cdf(last_reference, n, q)
        print(n, p, q, f"{rejection:.2%}")
```
