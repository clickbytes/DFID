# Information retained by full spectral readout

The [paired spectral forecast](SPECTRAL-PAIR-FORECAST.md) compresses each detected wavelength into one bit. This study compares that summary with ideal continuous wavelength readout. It conditions on photon counts and assumes the background is known, centred and twice as broad as the component lines. It ignores detector sampling, read noise and calibration drift in the background.

Let φ be the standard normal density and x wavelength relative to the midpoint in observed line standard deviations. The conditional photon density is

    f(x) = [(1−c) φ(x+D/2−b) + (1+c) φ(x−D/2−b)]/4 + φ(x/2)/4.

Here c is source contrast, D is line separation and b shifts the source lines. The first term and background each integrate to one half. Evaluate per-photon Fisher information at c = b = 0. If b is freely fitted, subtract the squared cross term divided by the shift information. This is the local profile information for c.

| D | Two bins, known shift | Full readout, known shift | Full readout, fitted shift | Fraction of full information left after fitting shift |
|---:|---:|---:|---:|---:|
| 0.5 | 0.009743 | 0.012711 | 0.000014 | 0.11% |
| 1 | 0.036658 | 0.046772 | 0.000906 | 1.94% |
| 2 | 0.116516 | 0.139807 | 0.044057 | 31.51% |
| 4 | 0.227767 | 0.263945 | 0.242680 | 91.94% |

With a calibrated shift, two bins retain about 78% of full contrast information at D = 1. With an independently fitted shift in each region, the two-bin profile information is zero for this model. A single bin probability has one independent degree of freedom, with nonzero derivatives for both c and b. Full readout retains changes in spectral shape, but at D = 1 only 1.94% of its calibrated information remains. At D = 2 the fitted-shift information is about 49 times larger than at D = 1. The comparison is per detected event and excludes optical throughput. These are local information values, distinct from detection power at a finite contrast.

A finite number of wavelength channels may recover some of the shape information. Compare candidate bin edges against this continuous upper reference using their integrated probabilities and derivatives. Preserve raw spectral samples and the wavelength calibration during the bench study so both summaries can be evaluated on the same exposure.

## Reproduce the table

```python
from scipy.integrate import quad
from scipy.stats import norm

def density_and_derivatives(x, separation):
    half = separation / 2
    left, right = norm.pdf(x + half), norm.pdf(x - half)
    density = (left + right + norm.pdf(x / 2)) / 4
    contrast = (right - left) / 4
    offset = ((x + half) * left + (x - half) * right) / 4
    return density, contrast, offset

for separation in (.5, 1, 2, 4):
    def fisher(first, second):
        def integrand(x):
            terms = density_and_derivatives(x, separation)
            return terms[first] * terms[second] / terms[0]

        return quad(integrand, -15, 15, epsabs=1e-12)[0]

    contrast, cross, offset = fisher(1, 1), fisher(1, 2), fisher(2, 2)
    profile = contrast - cross**2 / offset
    two_bins = ((2 * norm.cdf(separation / 2) - 1) / 2)**2
    print(separation, f"{two_bins:.6f}", f"{contrast:.6f}",
          f"{profile:.6f}", f"{profile / contrast:.2%}")
```
