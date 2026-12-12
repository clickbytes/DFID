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

## Breaking the ambiguity with a central wavelength band

Retain the left and right halves and split each at a distance of two line SD from the midpoint. This four-bin acquisition preserves the original two totals and adds the fraction inside the central band. A three-bin partition with edges at −2 and +2 also measures the central fraction but merges the original left and right central counts. This exploratory comparison uses only the target aperture to distinguish the two specific F038 scenes.

With lines at ±1 and unit width, either source line places Φ(1)−Φ(−3) of its events in the centre. Assume a centred Gaussian background of width w in line SD units. The corresponding background fraction is 2Φ(2/w)−1. For a known w = 2 these probabilities differ. The central count therefore carries information about the source fraction independent of the mixture contrast. The original signed difference then constrains the product of source fraction and contrast.

At 1600 target events, choose the largest lower-tail critical count with at most 5% probability under the specific equal-contrast witness, assuming w = 2. Reject that witness for a central count of 1239 or fewer. Keep this threshold fixed as the true background width changes.

| True background width | Central fraction under equal contrast | Central fraction under positive difference | False alarm | Power |
|---:|---:|---:|---:|---:|
| 1.9 | 0.79939 | 0.77460 | 0.74% | 50.13% |
| 2.0 | 0.79179 | 0.76235 | 4.70% | 87.71% |
| 2.1 | 0.78456 | 0.75071 | 16.83% | 98.74% |

The nominal model breaks the exact two-bin ambiguity at the same photon count. A 5% width error in one direction triples the false-alarm rate, while the other direction costs more than 37 percentage points of power. This test distinguishes two specified scenes. A claim about arbitrary equal-contrast pairs would need a composite null covering their allowed source fractions and spectral shapes. The band choice is exploratory. Verify its response on held-out blank and single-line measurements before using it for selection.

```python
from math import sqrt
from scipy.stats import norm, binom

e = (3.3 - sqrt(3.3**2 - 1.2)) / 2
line = norm.cdf(1) - norm.cdf(-3)

def central(fraction, width):
    background = 2 * norm.cdf(2 / width) - 1
    return fraction * line + (1 - fraction) * background

nominal = central(.60 + e, 2)
k = int(binom.ppf(.05, 1600, nominal)) - 1
assert binom.cdf(k, 1600, nominal) <= .05 < binom.cdf(k+1, 1600, nominal)
for width in (1.9, 2., 2.1):
    p = central(.60 + e, width)
    q = central(.60 - e, width)
    print(width, k, f"{p:.5f}", f"{q:.5f}",
          f"{binom.cdf(k, 1600, p):.2%}", f"{binom.cdf(k, 1600, q):.2%}")
```

Independent review identified two failure controls. At w = 2 a different equal-contrast scene with target fraction 0.50643824 has the same central count probability as the alternative and triggers the rule about 87.71% of the time. At w = 2 / Φ⁻¹((1 + line)/2) ≈ 1.42343, the background and the equal mixture of the lines have identical central mass. By symmetry they match in each of the four bins. The entire four-bin distribution then depends on the product fc, and the original F038 pair is again indistinguishable.

## When both apertures see the same background

**F040 · Exploratory analytical check.** Can a reference measurement protect the F039 decision against uncertainty in background width? Keep the two F038 scenes, independent counts conditional on fixed widths and 1600 detections per aperture. The reference now contributes another 1600 observations beyond the target used by F039. This comparison assumes both spectra are already available.

Call the central counts T and R. Under the alternative, fewer source photons contribute in the target and more in the reference. For these widths, source photons are more likely to fall in the central band than background photons. Both changes therefore lower T − R. Declare the alternative when T − R ≤ k. Choose the largest integer k controlling false alarms at 5% over the stated range. Compare minimum power with 80%.

| Width range | Widths | k | False alarm ceiling | Power floor |
|---|---|---:|---:|---:|
| 2 | Fixed | 32 | 4.74% | 98.88% |
| 1.98–2.02 | Shared | 30 | 4.79% | 98.53% |
| 1.98–2.02 | Separate | 25 | 4.72% | 95.52% |
| 1.90–2.10 | Shared | 21 | 4.65% | 95.57% |
| 1.90–2.10 | Separate | −3 | 4.72% | 25.72% |
| 1.80–2.20 | Shared | 10 | 4.75% | 86.36% |
| 1.80–2.20 | Separate | −38 | 4.89% | 0.015% |

Bounds round outwards. For separate widths every pair in the square is allowed. At 1.90–2.10 the exact worst power rounds to 25.73%. Applying the shared cutoff of 21 when the actual widths are 2.10 in the target and 1.90 in the reference produces **25.45% false alarms**. A common width is a consequential calibration assumption even in this idealized example.

**Continuous coverage.** Condition on R = r and sum the target binomial CDF at r + k against the reference mass. Widening the background decreases central probability. The rejection probability thus increases with target width and decreases with reference width. Opposite corners give the extremes for a square. Cover the shared diagonal with 400 small squares and use the same corner bounds in each. An allowed pair at k + 1 violates the false-alarm constraint in every row. The bounds cover intermediate widths subject to numerical precision. They do not include uncertainty in line shape or source fractions beyond the two witnesses.

Replay the final Python block from the repository root with `python3 -` on standard input (base 67884e2, Python 3.13.5, NumPy 2.2.4, SciPy 1.15.3, about 1.5 s). All rows evaluated, no random draws or holdouts.

```python
from scipy.stats import norm,binom
import numpy as np
from math import sqrt
e=(3.3-sqrt(3.3**2-1.2))/2
s=norm.cdf(1)-norm.cdf(-3)
n=1600
r=np.arange(n+1)
def tail(t,u,a,k):
    def p(w,f):
        b=2*norm.cdf(2/w)-1
        return b+f*(s-b)
    return binom.pmf(r,n,p(u,.5-a*e)) @ binom.cdf(r+k,n,p(t,.6+a*e))
for err,k,j in [(.02,30,25),(.1,21,-3),(.2,10,-38)]:
    lo,hi=2-err,2+err
    edges=np.linspace(lo,hi,401)
    for common,cut in [(True,k),(False,j)]:
        cells=list(zip(edges[:-1],edges[1:])) if common else [(lo,hi)]
        upper=max(tail(y,x,1,cut) for x,y in cells)
        lower=min(tail(x,y,-1,cut) for x,y in cells)
        witness=tail(lo if common else hi,lo,1,cut+1)
        assert upper <= .05 < witness
        print(err,common,cut,upper,lower,witness)
print(tail(2,2,1,32),tail(2,2,-1,32),tail(2,2,1,33))
print(tail(2.1,1.9,1,21))
```

Independent review reversed the conditioning and summed over T. On 101 equally spaced shared widths it found minimum power 95.61% for 1.90–2.10. The full 101 × 101 square reproduced both adverse corners. Even widths 1.91 and 1.90 give 5.17% false alarms at k = 21. Measure blank light simultaneously through both paths and repeat after setup changes. Report an upper bound on mismatch and carry it into the decision rule. An inconclusive blank comparison cannot establish equality.
