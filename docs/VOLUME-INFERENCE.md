# Blind inference from slab means

The [estimator](../sim/src/Application/VolumeInference.cs) consumes a side length, one or four contiguous slabs of equal thickness, measured means and a common noise standard deviation. It has no scene type, truth, seed or distance input. A flattened element is indexed by `slab * side² + y * side + x`. All five result arrays use this order. The first slab is nearest. A slab contains `side / slabs` cells along the sightline.

## Model and interpretation

A latent slab mean m has an independent uniform prior over [0,1]. For positive noise σ the observation is m plus zero-mean Gaussian noise of known standard deviation σ. Values outside [0,1] remain valid observations. Conditional on a measurement x, the posterior is Gaussian with center x and width σ truncated to [0,1]. The output gives its mean and equal-tailed 95% credible interval. A zero-noise measurement must lie in bounds and yields a point interval.

Let Q be standard Gaussian survival, φ its density, a = −x/σ, b = (1−x)/σ and Z = Q(a)−Q(b). The posterior mean is x + σ(φ(a)−φ(b))/Z. The p quantile is x + σ Q⁻¹((1−p)Q(a) + p Q(b)). These are model-conditional estimates. Empirical coverage depends on the data generator, calibration and validity of the prior.

| Status | Meaning |
|---|---|
| MISSING | No measurement. Mean and endpoints stay null. |
| EXACT | Noiseless and either one cell thick or the mean is an endpoint, fixing every bounded cell. |
| EXACT_DEPTH_UNRESOLVED | Noiseless interior mean spanning multiple cells. |
| INFERRED | Noisy measurement of a single cell. |
| INFERRED_DEPTH_UNRESOLVED | Noisy measurement spanning multiple cells, even if numerical rounding collapses the interval. |

For a complete four-slab sightline with nonzero total estimated intensity, `NearProbability` stores the share of the total assigned to **each** slab. Equal thickness cancels. This plug-in calculation divides each posterior mean by the sum of all four means. The ratio of expectations can differ from the expected ratio. Only the first entry along the ray refers to the nearest slab. One slab, missing companion measurements or zero total imply null shares. A measured zero can yield a positive posterior mean under nonzero noise.

For thickness n and mean m, the method `Alternatives(n, m)` returns opposite allocations of total mass n m. Fill the nearest cells to one until the remainder is fractional, and reverse this vector for the far allocation. Both have the same projected mean. Each individual cell can range from max(0, n m − n + 1) to min(1, n m). These are deterministic bounds given a mean. Applied to a posterior mean, the alternatives illustrate the ambiguity conditional on that chosen value. A finer depth grid alone cannot identify the original placement.

## Numerical implementation

[BoundedGaussian](../sim/src/Application/BoundedGaussian.cs) reflects measurements above 0.5. For σ ≤ 1 and reflected x ≥ −8σ it uses the formulas above. Two polynomials approximate the scaled Gaussian survival and inverse survival at the required quantiles. They are generated at Chebyshev roots and evaluated by Horner's rule. Gaussian arguments of magnitude at least 12 use their limiting tail values. The inverse survival uses symmetry and the variable r = sqrt(−2 log q) for q ≤ 0.5.

For broader noise or larger negative excursions, the code integrates in the variable t = m / w, where w = min(1, σ²/|x|) for negative x and w = 1 otherwise. Removing the constant from the log density keeps the exponent finite. When w < 1 the exponent is −t − (w/σ)² t²/2. Integration stops at min(1/w, 40). Beyond 40 the omitted scaled mass is bounded by exp(−40). Eight-point Gauss–Legendre integration on each unit segment gives mass and first moment. Bisection in the relevant segment gives each quantile. Subnormal widths may round to zero.

Run the standalone controls from sim with .NET 10 on PATH.

```sh
dotnet run --project tests/Inference -c Release
```

[Independent reference generation](../sim/tests/Inference/reference.py) is optional and requires Python with mpmath 1.3.0. The regular controls use only .NET. Generate the two polynomial tables at 75 decimal digits and the slower direct quadrature and bisection fixtures at 90 decimal digits with these commands.

```sh
python3 tests/Inference/reference.py
python3 tests/Inference/reference.py --quadrature
```

The [checks](../sim/tests/Inference/Checks.cs) use absolute tolerance 5 × 10⁻¹³ for the fixed quadrature cases, including observations at the branch boundary, its tail side and broad noise. They also cover reflection, the uniform limit, tiny widths, invalid inputs, normalized shares, missingness and the paired allocations. These tests cover selected values and do not establish an error bound on the full floating-point domain.
