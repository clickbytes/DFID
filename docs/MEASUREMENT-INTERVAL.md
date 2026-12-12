# A5 supplemental confidence set for a slab mean

This [measurement diagnostic](../sim/src/Application/MeasurementInterval.cs) evaluates the stated noise model. It leaves the [uniform-prior estimates and credible intervals](VOLUME-INFERENCE.md) and the [original volume protocol](VOLUME-PROTOCOL.md) unchanged. It uses no scene prior, fitted coefficient or depth allocation.

## Construction and coverage

Let the true slab mean m lie in [0,1]. For an observed reading x and known Gaussian noise standard deviation σ, form

$$C(x) = [x - zσ, x + zσ] \cap [0,1], \qquad z = 1.959963984540054.$$

For any fixed m in the support, the event m ∈ C(X) is exactly the event |X − m| ≤ zσ. If X = m + σZ for a standard normal Z and σ > 0, the repeated-measurement coverage is 2Φ(z) − 1 ≈ 0.95, including at the support boundaries. At σ = 0 and X = m the set is the singleton {m} with coverage one. The 95% statement is pointwise for a single mean. It gives no joint guarantee across a field and no confidence bounds for individual voxel values within a slab.

An equal-tailed Bayesian credible interval answers a different question about posterior mass. A continuous uniform prior and finite positive noise place no posterior mass exactly at zero. In exact arithmetic a central equal-tailed interval then excludes a true boundary value of zero. The measurement confidence set includes zero whenever |x| ≤ zσ. This distinction motivates reporting both diagnostics separately.

## Counting rules

Use `MeasurementInterval.From(observed, noise)` and then `Contains(mean)` in the evaluator. Null readings preserve missingness. Nonfinite numeric inputs, negative noise and true means outside the support are invalid.

| Status | Endpoints | Coverage event |
|---|---|---|
| MISSING | Both null | Null. Exclude from the observed denominator and record the missing count. |
| EMPTY | Both null | False. Count as a miss in the observed denominator. |
| EXACT | Noiseless in-range singleton | True exactly at the measured value. |
| INTERVAL | Positive-noise intersection, possibly a singleton | True if the mean lies between the inclusive bounds. |

Divide covered readings by all observed readings, including empty sets. Return unknown coverage if every reading is missing. Report empty and missing counts separately. A measured zero is an observed value. A reading whose full interval falls below zero or above one yields EMPTY, including an impossible out-of-support reading at zero noise. Clipping both endpoints independently would create a false singleton in that case.

The nominal guarantee assumes the specified additive, unbiased, known-scale Gaussian measurement and observations retained independently of the noise for a given m. Unknown bias, a fitted or incorrect noise scale, detector saturation or value-dependent censoring can change coverage. Correlated readings can still have the stated marginal coverage but cannot be counted as independent replications. Preserve the study's seed clusters when aggregating evidence. Floating-point rounding can collapse very narrow intervals near the limits of resolution.

## Deterministic checks

From the sim directory run `dotnet run --project tests/Inference -c Release`. The [standalone checks](../sim/tests/Inference/Checks.cs) cover reflection, endpoint inclusion, exact contact, a one-step disjoint tail, empty versus missing denominators, noiseless samples, invalid inputs and extreme finite scales.
