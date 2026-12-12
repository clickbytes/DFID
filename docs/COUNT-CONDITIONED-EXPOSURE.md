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
