# Synthetic observation budget

The [cost model](../sim/src/Application/ObservationBudget.cs) compares one column reading and four equal depth averages on the same ray. Its budget is a dimensionless measure of effort. It assigns independent Gaussian errors in density units. The terms called shot and read describe exposure scaling only. No photon rate, detector design, throughput, physical exposure duration or mechanism to resolve distance follows from this proxy.

## Allocation

Let K be 1 or 4, B the total budget per ray, h the setup cost per reading, s the reference SD and f the fraction of variance due to the read term at unit exposure. Every reading receives the same exposure.

$$
t=\frac{B-Kh}{K},\qquad
V_{\mathrm{shot}}=\frac{s^2(1-f)}{t},\qquad
V_{\mathrm{read}}=\frac{s^2 f}{t^2}.
$$

`Allocate(K, B)` reports setup total Kh, per-reading exposure t, both variance terms, per-reading SD and equivalent column SD. The latter is the standard deviation of the unweighted average of all K independent measurements. This identity assumes complete rays, equal slab thickness and equal errors. Correlation or missing samples would change it. The model describes a common error level for all densities and ignores background, saturation and detector calibration.

$$
\sigma_{\mathrm{reading}}=\sqrt{V_{\mathrm{shot}}+V_{\mathrm{read}}},\qquad
\sigma_{\mathrm{column}}=\frac{\sigma_{\mathrm{reading}}}{\sqrt{K}}.
$$

At zero setup and f = 0, splitting B among K readings preserves equivalent column SD. With a nonzero read component and zero setup, the variance of the column average becomes s²((1−f)/B + Kf/B²). Setup further reduces usable exposure. Matched column precision controls the error of one particular summary. It leaves K distinct constraints on the internal distribution.

## Inverse and numerical checks

`RequiredBudget(K, targetColumnSd)` solves for total ray budget given a target column SD d. Define q = s/(d√K), a = (1−f)q² and b = √f q. Solve t² − at − b² = 0 using the positive root.

$$
B=K\left(h+\frac{a}{2}+\sqrt{\left(\frac{a}{2}\right)^2+b^2}\right).
$$

The implementation factors out the larger of a and b before squaring. Forward variance calculations separate binary exponents to avoid spurious overflow or underflow in intermediate products. Require finite positive reference and target SDs, finite nonnegative setup, f in [0,1] and positive representable exposure. Undefined allocations, unrepresentable positive variance terms, overflowing total variance and inverse budgets that fail forward verification within relative tolerance 1e−10 raise `ArgumentException`. A target that would disappear in the rounding of B at a large setup is rejected.

For s = 0.05, h = 0.05, f = 0.25, K = 4 and B = 1, each reading gets t = 0.2. The variance terms are 0.009375 and 0.015625. Equivalent column SD is √0.00625. Matching the single reading at B = 1 requires total budget 87/55 for four readings.

From `sim`, run the [standalone regression checks](../sim/tests/Budget/Checks.cs) with `dotnet run --project tests/Budget/BudgetChecks.csproj -c Release`. They exercise both geometries, the pure and mixed terms, monotonicity, inverse consistency, setup boundaries, nonfinite inputs and extreme but representable scales. No scene samples are needed.
