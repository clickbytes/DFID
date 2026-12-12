# B1 — empirical Bayes estimate of bounded slab means

The [sparse estimator](../sim/src/Application/SparseInference.cs) tests whether an extra prior component near zero can improve estimates for low-density slab means. It uses exactly one measured array, its shape and the common Gaussian noise SD. All nonmissing scalars in that array contribute to a single fitted weight. Each invocation starts a new fit. Scene classes, seeds, true densities, competing measurements and previous fits are unavailable to the estimator.

## Input and output

Call `SparseInference.Infer(side, slabs, observations, noise)` in `DFID.Sim.Application`. The shape, slab-major order, depth flags and normalized intensity shares follow the [uniform reference](VOLUME-INFERENCE.md). One or four equal depth slabs are supported. Missing measurements stay null. An incomplete ray has no normalized shares. The normalized estimate divides each posterior mean by the sum of all means on the complete four-slab ray.

The returned `SparseFit` contains the following fields.

| Field | Interpretation |
|---|---|
| Estimate | Posterior mean, equal-tailed 95% interval, normalized shares and status for each slab sightline |
| Weight | Fitted prior probability of the narrow component, or null when no fit is made |
| Iterations | 48 bisections for an interior optimum, zero at a boundary or when fitting is bypassed |

The numerical contract accepts positive SD from 0.025 through 0.25 and finite readings from −4 through 5, inclusive. Out-of-range values are rejected and never clipped. With SD zero the existing exact estimator accepts only readings in [0,1] and bypasses fitting. An entirely missing input likewise has no fitted weight. Neither prior identifies the allocation of density within a slab.

## Likelihood and fit

Let c = 0.01 and m be the latent slab mean. The prior has mixture weight w on a uniform distribution over [0,c] and weight 1−w on a uniform distribution over [0,1]. Both components are continuous. Even w = 1 permits every mean in [0,c]. There is no point mass at zero.

For a reading x with known Gaussian SD σ, let A(x) and B(x) be the integrals of the likelihood over [0,c] and [c,1]. The narrow model has marginal density A/c and the broad model A+B. Write r = A / (c(A+B)). The log marginal likelihood, apart from a constant independent of w, is

$$\ell(w)=\sum_i\log(1-w+w r_i).$$

Its derivative is the sum of (r−1)/(1−w+w r). The second derivative is the negative sum of squares of those terms. The algorithm therefore chooses w = 0 when the derivative at zero is nonpositive, including a flat likelihood. Otherwise it chooses w = 1 when the derivative at one is nonnegative. For an interior optimum the sign of the derivative selects a half interval at every bisection. The reported weight is the midpoint of the final bracket.

## Posterior and numerical limits

The posterior probability q of m ≤ c is proportional to (1−w+w/c)A, with remaining unnormalized mass (1−w)B. The [segment calculations](../sim/src/Application/SparseSegment.cs) normalize these two masses in log space. Each conditional posterior is a Gaussian truncated to its own segment. Average the two conditional means with weights q and 1−q. For quantile level p ≤ q invert the lower segment at p/q. Otherwise invert the upper segment at (p−q)/(1−q). This computes the quantiles of the mixture directly. With w = 0 the original uniform estimator runs unchanged.

The same Gaussian survival approximations as the reference operate in the central region. When a reading lies more than eight SDs beyond a segment edge, scale distance from that edge by σ/a, where a is the positive offset in SDs. After extracting the common exponential factor, the integrand in scaled coordinates is exp(−t−t²/(2a²)). Integrate by eight-point Gauss–Legendre quadrature on intervals of length at most one up to the segment end or t = 40. The omitted integral is bounded by exp(−40). Bisection in the relevant interval recovers tail quantiles. Negligible likelihood ratios or posterior masses can round to zero or one in double precision.

## Checks and interpretation

From sim with .NET 10 on PATH run `dotnet run --project tests/Sparse -c Release`. The [checks](../sim/tests/Sparse/Checks.cs) use hand-built arrays and [independent adaptive Simpson integration](../sim/tests/Sparse/Quadrature.cs) in the original mean coordinates. They verify endpoint score signs, interior score residuals below 10⁻⁸, posterior means and integrated probabilities at the reported bounds to absolute tolerance 2 × 10⁻¹⁰. Cases include both fitted endpoints, optima within 10⁻⁵ of those endpoints, extreme tails, the SD limits, missing scalars, known zeroes and exact measurements. These checks cover selected values and do not provide a uniform floating-point error bound.

A shared weight assumes exchangeable means with a common distribution and a common known measurement SD. Spatial correlation, atypical scenes and informative missingness can undermine that approximation. The fitted weight is estimated from the same readings used for reconstruction. The credible intervals condition on this estimate and omit its uncertainty. Evaluate coverage separately near zero and elsewhere under each measurement budget. Retain the [measurement confidence set](MEASUREMENT-INTERVAL.md) as a distinct known-noise diagnostic. A fitted sparse prior alone cannot establish scientific calibration.
