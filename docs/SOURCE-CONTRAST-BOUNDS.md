# Which spectral differences support an intrinsic source claim?

The [two-sample test](COUNT-CONDITIONED-EXPOSURE.md#two-unknown-spectra) detects changes in observed bin fractions. This exploratory calculation asks a different question. Can we infer that the target source contrast exceeds the reference source contrast even when the backgrounds differ?

## Conservative comparison

Assume fixed independent binomial counts per aperture, a symmetric background, known aligned templates at D = 2 and a strictly positive bounded source fraction in each aperture. If p is the detected right-bin probability and f is the source fraction, then c = 2(p−0.5)/(fg), with g = 2Φ(1)−1. Use the exact one-sided 97.5% lower probability limit for the target and upper limit for the reference. Minimize the transformed target lower bound over its allowed source fractions and maximize the reference upper bound over its own range.

Declare an increase only if the resulting target lower bound exceeds the reference upper bound. Flag impossible bounds outside physical support as incompatible with the model if the target lower bound exceeds 1 or the reference upper bound falls below −1. When a source fraction can vanish, report unknown. Under the assumed deterministic fraction bounds, the union bound limits a false declaration of increase to 5%. An estimated calibration interval that may miss the true fraction needs its own error allocation. An unmodelled spectral shift can invalidate the transformation.

## Representative cases

Set the true source fractions to 0.60 and 0.50 for target and reference. The allowed range in each aperture is centred on its true fraction in this illustration. The reference contrast is 0.25. For the null, the target contrast is also 0.25. For power, its contrast is 0.50. Average decisions directly over both binomial count distributions.

| Counts per aperture | Half-width of fraction range | False intrinsic increase | Power |
|---:|---:|---:|---:|
| 1600 | 0 | 0.259% | 44.27% |
| 1600 | 0.02 | 0.146% | 32.84% |
| 1600 | 0.05 | 0.060% | 18.80% |
| 6400 | 0 | 0.273% | 99.42% |
| 6400 | 0.02 | 0.081% | 97.22% |
| 6400 | 0.05 | 0.011% | 84.30% |

At 6400 counts and exact source fractions the earlier observed-equality test rejected 24.50% of the equal-intrinsic-contrast cases. The new comparison incorrectly declares an intrinsic increase in about 0.27%. Its conservative construction costs power at 1600 counts. Neither calculation estimates calibration accuracy on a real instrument. An independent count summation confirmed the 6400-count results and exposed a sensitivity to the true fractions. Keep the decision bounds fixed at 0.60 ± 0.05 and 0.50 ± 0.05. Move the actual target share to 0.55 and the reference share to 0.55. Power falls from 84.30% to 36.45%. With half-width 0.02 and actual shares 0.58 and 0.52, power is 91.26%. A pointwise pass at the centre cannot establish the target across the calibration range.

## Reproduction

The arrays of transformed limits are monotone in the counts. For each reference count, binary search gives the first rejecting target count. The upper endpoint excludes incompatible target counts. This reduces the sum to a single pass over reference outcomes after the searches.

```python
import numpy as np
from scipy.stats import beta, binom, norm

gain = 2 * norm.cdf(1) - 1
for n in (1600, 6400):
    x = np.arange(n + 1)
    lower = np.zeros(n + 1)
    lower[1:] = beta.ppf(.025, x[1:], n - x[1:] + 1)
    upper = 1 - lower[::-1]
    reference_mass = binom.pmf(x, n, .5 + .25 * .5 * gain / 2)
    for error in (0., .02, .05):
        def minimum_contrast(probability, fraction):
            scale = np.where(probability >= .5, fraction + error, fraction - error)
            return 2 * (probability - .5) / (gain * scale)

        target_lower = minimum_contrast(lower, .6)
        reference_upper = -minimum_contrast(1 - upper, .5)
        first = np.searchsorted(target_lower, reference_upper, side="right")
        stop = np.searchsorted(target_lower, 1., side="right")
        results = []
        for contrast in (.25, .50):
            p = .5 + contrast * .6 * gain / 2
            chance = binom.sf(first - 1, n, p) - binom.sf(stop - 1, n, p)
            valid = (first < stop) & (reference_upper >= -1)
            results.append(reference_mass @ np.where(valid, chance, 0.))
        print(n, error, f"{results[0]:.3%}", f"{results[1]:.2%}")
        if n == 6400:
            target_p = .5 + .50 * (.60 - error) * gain / 2
            reference_p = .5 + .25 * (.50 + error) * gain / 2
            chance = binom.sf(first - 1, n, target_p) - binom.sf(stop - 1, n, target_p)
            power = binom.pmf(x, n, reference_p) @ np.where(valid, chance, 0.)
            print("endpoint power", f"{power:.2%}")
```

## An exact ambiguity from background dilution

There is a limit to what more counts can fix. In the aligned two-bin model the observed probability depends on the product fc. Suppose the only external calibration information is that the target source fraction is in [0.60−e, 0.60+e] and the reference fraction is in [0.50−e, 0.50+e]. Allow their errors to vary independently. Hold total apparent rates fixed.

Consider an alternative with target contrast 0.50, reference contrast 0.25 and source fractions at the lower target and upper reference endpoints. To reproduce the same observations with the smallest possible target contrast and largest possible reference contrast, use the other two endpoints. The required contrasts are

    cT = 0.50 (0.60−e)/(0.60+e)
    cR = 0.25 (0.50+e)/(0.50−e).

They coincide when 2(0.60−e)(0.50−e) = (0.60+e)(0.50+e). The smaller root of e² − 3.30e + 0.30 = 0 is approximately 0.09356. Both contrasts at that root are about 0.3651.

| Case at the boundary | Target contrast | Reference contrast | Target source share | Reference source share |
|---|---:|---:|---:|---:|
| Positive difference | 0.5000 | 0.2500 | 0.50644 | 0.59356 |
| Equal contrast | 0.3651 | 0.3651 | 0.69356 | 0.40644 |

At full precision the two products agree separately in each aperture. Both cases therefore give the same joint distribution of the counts at every exposure. A rule that declares an increase in at most 5% of the equal-contrast case must do so in at most 5% of this alternative as well. Wider allowed ranges contain the same witness pair. This is a worst-case impossibility result for these centres, contrast choices and two-bin data. A narrower range can still give poor finite-sample power, as F037 illustrates. Independently measured background or additional wavelength structure could distinguish the two cases.

```python
from math import sqrt, isclose

e = (3.3 - sqrt(3.3**2 - 1.2)) / 2
common = .50 * (.60 - e) / (.60 + e)
assert isclose(common * (.60 + e), .50 * (.60 - e), abs_tol=1e-14)
assert isclose(common * (.50 - e), .25 * (.50 + e), abs_tol=1e-14)
print(e, common)
```
