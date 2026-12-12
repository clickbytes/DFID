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

## Reproduce the calculation

The upper tail sums over every possible reference right count. This calculation uses Python, NumPy and SciPy.

```python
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
```
