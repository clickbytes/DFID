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

## Finite wavelength channels

Partition the range from −4 to +4 line SD into equal intervals and include each exterior tail in the adjacent end bin. Apply the partition to individual photon wavelengths with the same conditional event budget. The table gives the percentage of continuous **fitted-shift** information recovered by each nested partition.

| Line separation D | 2 channels | 4 channels | 8 channels | 16 channels | 32 channels |
|---:|---:|---:|---:|---:|---:|
| 1 | 0% | 65.81% | 77.07% | 93.71% | 98.33% |
| 2 | 0% | 80.62% | 81.02% | 94.62% | 98.51% |
| 4 | 0% | 85.48% | 95.72% | 98.87% | 99.66% |

Sixteen channels are the first tested partition to retain at least 90% in all three cases. At D = 1, 93.71% of the fitted-shift information still amounts to only about 1.8% of continuous information with known shift. The channel count is a compression result for this range, line shape and calibration model. It excludes read-noise penalties and throughput changes. Use this partition as an offline comparison on the same recorded samples before changing acquisition settings.

To reproduce, append the following to the preceding script inside its outer loop after calculating the continuous profile. The contrast and shift derivatives are integrated analytically by differences of the CDF and PDF at the channel boundaries. Projecting one weighted derivative onto the orthogonal complement of the other avoids subtracting two almost equal Fisher terms.

```python
    import numpy as np

    if separation < 1:
        continue
    for channels in (2, 4, 8, 16, 32):
        edges = np.r_[-np.inf, np.linspace(-4, 4, channels + 1)[1:-1], np.inf]
        half = separation / 2
        left, right = norm.cdf(edges + half), norm.cdf(edges - half)
        mass = np.diff((left + right) / 4 + norm.cdf(edges / 2) / 2)
        contrast_score = np.diff((right - left) / 4) / np.sqrt(mass)
        shift_integral = -(norm.pdf(edges + half) + norm.pdf(edges - half)) / 4
        shift_score = np.diff(shift_integral) / np.sqrt(mass)
        projection = contrast_score - shift_score * (
            (contrast_score @ shift_score) / (shift_score @ shift_score)
        )
        print(separation, channels, f"{(projection @ projection) / profile:.2%}")
```

## Exposure time for a calibration line

Suppose an independent calibration exposure measures the same shift b as the science exposure. Reserve a fraction f of the elapsed exposure time for calibration and ignore switching overhead. Let A, B and C be the science Fisher terms for contrast, their cross term, and shift, respectively, per science photon. Let J be the shift information per calibration photon multiplied by the calibration-to-science detection rate ratio. Under ideal Gaussian centroid measurement with calibration line SD w in science line SD units, the shift information per calibration photon is 1/w².

The combined profile information per expected science photon at full exposure is

    I(f) = (1−f) A − (1−f)² B² / [(1−f) C + f J].

The initial benefit is positive if B²J/C² exceeds A − B²/C. Optimize the expression including the endpoints. The table gives the best time fraction allocated to calibration and the resulting information relative to a perfectly known shift with all exposure time spent on science.

| Line separation D | Calibration information J | Calibration time | Fraction of ideal science information |
|---:|---:|---:|---:|
| 1 | 0.25 | 43.9% | 31.1% |
| 1 | 1 | 28.3% | 51.2% |
| 1 | 4 | 16.6% | 69.5% |
| 2 | 0.25 | 27.0% | 46.1% |
| 2 | 1 | 18.9% | 63.5% |
| 2 | 4 | 11.2% | 78.1% |
| 4 | 0.25 | 0.0% | 91.9% |
| 4 | 1 | 0.0% | 91.9% |
| 4 | 4 | 1.7% | 92.6% |

For D = 1 and J = 1 the optimal split gives about 26 times the information of a science-only exposure with freely fitted shift. The optimal split for D = 4 saves practically no information when J = 4. For a bench test, estimate effective J from repeated centroid fits and check that the calibration line constrains the science shift at the relevant detector position and time. A non-common shift, instability between exposures or switching overhead changes the allocation.

Append this block inside the first reproduction loop after evaluating the continuous Fisher terms. Compare the bounded optimizer output to the endpoint f = 0 explicitly.

```python
    from scipy.optimize import minimize_scalar

    if separation < 1:
        continue
    for calibration in (.25, 1, 4):
        def information(fraction):
            science = 1 - fraction
            return science * contrast - (science * cross)**2 / (
                science * offset + fraction * calibration
            )

        solution = minimize_scalar(
            lambda f: -information(f), bounds=(0, 1), method="bounded"
        )
        best = max((0., solution.x, 1.), key=information)
        print(separation, calibration, f"{best:.1%}",
              f"{information(best) / contrast:.1%}")
```

## When more channels incur more read noise

Consider D = 2 and a single exposure that yields N expected electrons from source and background combined. Each wavelength channel has one independent read with RMS noise r electrons. At the balanced reference, use a local Gaussian approximation with variance fixed at Npᵢ + r² in channel i, where pᵢ is its photon fraction. The mean derivative is N times the corresponding probability derivative. Weight the derivatives by the inverse square root of that variance and project out shift as above.

| Expected electrons N | Read RMS r | 4 channels | 8 channels | 16 channels | 32 channels |
|---:|---:|---:|---:|---:|---:|
| 400 | 0 | 80.6% | 81.0% | 94.6% | 98.5% |
| 400 | 3 | 74.1% | 69.4% | 71.7% | 61.1% |
| 400 | 6 | 59.6% | 49.6% | 43.2% | 29.9% |
| 6400 | 3 | 80.2% | 80.2% | 92.6% | 94.4% |
| 6400 | 6 | 78.9% | 77.7% | 87.3% | 84.6% |

All values are relative to the continuous, zero-read-noise reference with fitted shift and the same expected counts. At 400 expected electrons and r = 3, four independently read channels retain more information than either 16 or 32 at these edges. At 6400 expected electrons the best option among the tested channels moves to 32. The comparison holds throughput fixed and uses the same line profile in each arm. At low counts the Gaussian calculation is an approximation to the Poisson plus electronic noise likelihood.

This is a change in **physical read count**. Combining 32 downstream digital samples into four groups already incurs the read noise of all 32 samples. With a fixed acquired data set and known covariance, coarsening cannot add information to an optimal analysis. Test both a native or pre-read binning mode, if supported, and software aggregation of the same raw frames. Measure the actual variance per channel, including shared electronics. For L reads with independent electronics, replace r² with Lr² for the summed exposure.

Append this block after the prior reproduction sections.

```python
for electrons, read_rms in ((400, 0), (400, 3), (400, 6), (6400, 3), (6400, 6)):
    ratios = []
    for channels in (4, 8, 16, 32):
        edges = np.r_[-np.inf, np.linspace(-4, 4, channels + 1)[1:-1], np.inf]
        left, right = norm.cdf(edges + 1), norm.cdf(edges - 1)
        mass = np.diff((left + right) / 4 + norm.cdf(edges / 2) / 2)
        weight = electrons / np.sqrt(electrons * mass + read_rms**2)
        contrast_score = weight * np.diff((right - left) / 4)
        shift_score = weight * np.diff(-(norm.pdf(edges + 1) + norm.pdf(edges - 1)) / 4)
        projection = contrast_score - shift_score * (
            (contrast_score @ shift_score) / (shift_score @ shift_score)
        )
        continuous_profile_at_two = 0.044056691419706084
        ratios.append(f"{(projection @ projection) / (electrons * continuous_profile_at_two):.1%}")
    print(electrons, read_rms, *ratios)
```

## Check against the Poisson plus read-noise likelihood

Let the recorded value be the sum of a Poisson count with mean λ and independent zero-mean Gaussian read noise. The observation density is the mixture q(y) of translated Gaussian densities weighted by the Poisson probabilities. Its derivative with respect to λ is q(y−1) − q(y), obtained by differentiating each Poisson probability. Compute the scalar Fisher weight by integrating the squared derivative divided by q(y). Use its square root in place of the fixed-variance Gaussian weight before projecting out the shift.

| Expected electrons N | Read RMS r | 4 channels | 8 channels | 16 channels | 32 channels |
|---:|---:|---:|---:|---:|---:|
| 40 | 3 | 43.12% | 32.49% | 24.95% | 15.39% |
| 40 | 6 | 17.91% | 11.87% | 7.82% | 4.31% |
| 400 | 3 | 74.08% | 69.44% | 71.84% | 61.36% |
| 400 | 6 | 59.60% | 49.67% | 43.33% | 30.03% |

The full likelihood preserves the four-channel lead for these count budgets and read-noise levels. At 400 expected electrons all estimates are within 0.3 percentage points of the fixed-variance results. At 40 expected electrons the result supports testing native coarse readout as a low-signal arm. It remains a local comparison at D = 2 for the declared edges and analogue noise model.

Use the same channel probabilities and projection as in the read-noise reproduction. Replace its weight with the following expression and use N = 40 and 400 with r = 3 and 6. The quadrature truncates the Poisson tail and integrates the digitizer input as a continuous variable.

```python
from scipy.integrate import trapezoid
from scipy.stats import poisson

def poisson_read_fisher(mean, read_rms, step=.05):
    last = int(poisson.isf(1e-13, mean)) + 1
    counts = np.arange(last + 1)
    reading = np.arange(-10 * read_rms, last + 10 * read_rms, step)
    probability = poisson.pmf(counts, mean)
    kernel = norm.pdf((reading[:, None] - counts) / read_rms) / read_rms
    density = kernel @ probability
    derivative = kernel @ (np.r_[0, probability[:-1]] - probability)
    return trapezoid(derivative**2 / density, reading)

# In the channel loop, after computing mass:
# weight = electrons * np.sqrt([poisson_read_fisher(electrons * p, read_rms) for p in mass])
```
