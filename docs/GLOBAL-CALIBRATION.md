# B6 — a shared calibration error in the volume mean

**Question.** Does a common measurement error invalidate the global mean's nominal 95% confidence interval when a pipeline treats the readings as independent? This is a synthetic downstream diagnostic of the [slab model](VOLUME.md). The target is a single dimensionless mean of the simulated emission-time density. It is separate from fingerprint matching, physical mass estimation and current-state forecasting.

## Preregistration

Freeze the [protocol](../sim/protocols/global-calibration-v1.json) before generating any seed 71000 through 71599. Development may use 700 through 709. Keep all 600 fresh clusters. Each seed selects one 16³ field from the six canonical families in protocol order by its zero-based index modulo six. This fixes 100 independent draws per family. The unit cube, 1000 ly centre distance, epoch zero reception and parallel rays follow the existing generator. There is no masking. Reject incomplete inputs.

1. For K = 1 or 4 slabs, generate M = K × 16² exact slab means. Add independent per-reading Gaussian noise of SD σ = 0.05 or 0.10 respectively. The independent component gives the same precision for the full ray under either geometry. Use the existing geometry-specific noise streams.
2. Keep the independent noise fixed within K across two paired conditions. The control has τ = 0. The challenge has τ = 0.005 and adds τ times one standard normal draw from the separate `global-calibration/v1` stream for the seed. Share this offset across every reading in the exposure and both geometries. Preserve the draw inside the synthetic generator. No estimator gets the realized offset, truth, seed, scene, paired condition or other geometry.
3. Compute the unbounded arithmetic mean of observed readings. The truth is the arithmetic mean of the N³ densities because all slabs have equal thickness. Do not truncate readings or confidence limits. Report naive and covariance-aware standard errors and pointwise two-sided intervals around the same observed mean.
4. Save 2,400 scored cells, 600 per geometry and offset condition. Record the truth mean, observed mean, interval bounds, coverage events, settings, code provenance and observation digests. Summarize bias and RMSE of the direct estimate and, exploratorily, of the averages of the [uniform](VOLUME-INFERENCE.md) and [sparse](SPARSE-INFERENCE.md) posterior means. Both posterior estimators use the correct marginal SD √(σ² + τ²) and ignore the dependence. They receive only the individual arm. Their global errors cannot decide the screen or establish calibration.

## Analytical control

Each reading has error εᵢ + b. Independent εᵢ have variance σ², and the independent shared offset b has variance τ². The exposure covariance has off-diagonal entries τ². The naive method knows each marginal variance but assumes zero cross-covariance.

$$s_{naive} = \sqrt{(σ^2+τ^2)/M}, \qquad s_{aware} = \sqrt{σ^2/M + τ^2}.$$

For either proposed standard error s, use the closed interval about the observed mean with half-width z s, where z = 1.959963984540054. Across repeated exposures, exact marginal coverage is 2Φ(z s / s_aware) − 1. The shared term leaves an error floor as the reading count increases. This formula assumes independent Gaussian components, correct scales, equal support and complete observations. A fixed unknown bias across repeated exposures is outside this model.

## Decision fixed in advance

Require every check for each geometry separately.

- In the zero-offset control the naive and aware intervals must be identical within that geometry and empirical coverage must lie in [0.92, 0.98]. The two geometries have independent measurement errors.
- With the offset present, aware empirical coverage must lie in [0.92, 0.98]. Naive empirical coverage must be within 0.07 of its theoretical value, inclusive.
- For each challenged seed compute aware hit minus naive hit. Its mean must have a lower 95% bootstrap endpoint strictly above 0.10. Resample 600 whole seed clusters with replacement 4,000 times using seeded .NET Random with seed 71999. Reuse the index sequence across geometries. Interpolate the 2.5% and 97.5% percentiles at fractional ranks p × 3999. Initial scene counts are fixed. Bootstrap draws sample clusters together across the six families without enforcing those counts, since the analytical error law does not depend on the scene.

At 95% coverage the binomial standard error across 600 independent exposures is about 0.009. The acceptance windows are engineering checks on the declared measurement process, without population-level or simultaneous confidence claims. The four cells per seed share evidence and cannot be counted as independent replications. Preserve failures, unknowns and the original thresholds. Use a fresh protocol for later tuning.

## Reproduction and scope

The [generator](../sim/src/Simulation/GlobalExposures.cs) releases measured values while retaining the shared draw internally. The [estimator](../sim/src/Application/GlobalInference.cs) consumes one complete array and its noise parameters. The [evaluator](../sim/src/Application/GlobalStudy.cs) joins truth and estimated intervals, checks pairing and computes the criteria above. Observation hashes protect the handoff within the run. Only summaries and digests are retained.

Run these deterministic development controls from sim with .NET 10 and Python 3 on PATH. The small test uses seeds 700–705. Its six clusters cannot resolve the frozen coverage window. Passing the software tests therefore includes checking a negative screen.

```sh
dotnet run --project tests/Global -c Release
dotnet run --no-build --project tests/Global -c Release -- --json | python3 -B tests/global_calibration.py --development
```

The full capture command is `./dfid experiment global protocols/global-calibration-v1.json runs/global-v1`. Repeating a previously opened experiment reproduces its evidence. It does not create a new holdout. Use `python3 -B tests/global_calibration.py runs/global-v1` to audit the saved files. The [Python oracle](../sim/tests/global_calibration.py) independently reconstructs additive errors from the SHA-256, SplitMix64 and Box–Muller streams, sums the diagonal and off-diagonal covariance terms, checks confidence limits, coverage and paired bootstrap decisions, and recomputes aggregate errors. It uses saved signal means and posterior estimates and does not reconstruct the underlying fields or posterior fits.
