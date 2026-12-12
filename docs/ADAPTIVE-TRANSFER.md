# How stable must the background be?

The [90-minute test](ADAPTIVE-BUDGET.md#f076--what-if-the-background-changes) failed when the background spectrum changed between calibration and observation. This follow-up asks where the decision starts to fail, whether more exposure protects a true tie and what a future calibration study should measure. All shifts below use the observed **source line standard deviation** as one unit. No physical stability has been measured.

## Design

Use [the budget model](ADAPTIVE-BUDGET.md#frozen-design) at 1c3efe7 with the six difficult settings, unchanged rates and both orderings plus the tie (cells 9–26). Use the simple [RatePair allocation](ADAPTIVE-RESULTS.md#f066--what-the-simpler-policies-learned) to isolate transfer from policy training. Give the scheduler the measured blanks. Hide the residual drift and true fractions. Keep the estimator and clock unchanged. Compare 90 and 105 minutes, the first supported and last tested durations in F074.

For each duration use residuals d = 0, ±0.0025, ±0.005, ±0.01, ±0.02 and ±0.05, positive first in every pair. On A the blank has centre x = 0, +0.1 or −0.1 and the background during science has centre x + d. On B negate both centres. The width is 2 throughout. Only the science background moves. The source lines keep their original shifts. The zero and largest residuals repeat conditions with new draws.

### Limit for long exposures

As a deterministic check, replace every measured rate in the [ranking rule](ADAPTIVE-PILOT.md#fixed-estimator) by its population rate. Let live time on each exposure grow without bound. Derive the residual term in the signed difference. Find the first positive and first negative offsets at which a true tie reaches either edge of the decision margin. Check the result using all four band masses and both fraction assignments, with absolute tolerance 1e−12 in signed response. Check whether any distinct ordering changes in this range. Report equality as a boundary. This calculation has no random inputs.

### Finite sessions

For 90 minutes followed by 105, use phases `transfer0` to `transfer21` in the order above. Use 16,384 sessions per cell and the existing [independent streams and prefixes](ADAPTIVE-PILOT.md#development-cells-and-random-numbers). Use six exposures with the same five seconds of overhead per exposure. Scale all live durations by (60 × minutes − 30) / 3,570. The two choices are locked after seeing the initial blank rates. In each session retain the same 18 potential count pairs as in the budget replay, one plan byte and one decision byte. Write records in phase, cell and session order.

Use the same [accuracy and error requirements](ADAPTIVE-BUDGET.md#acceptance) across the entire family. Allocate 0.025/(22 × 6 × 5) per tail for simultaneous 95% Clopper–Pearson intervals. A magnitude qualifies on this grid if all tested magnitudes up to it pass in **both** directions at the given duration. For each duration report the last supported magnitude, the next unresolved or excluded magnitude and every failure. An upper success bound below 80% or a lower error bound above 5% excludes a setting. Do not interpolate a safe operating range from the grid.

Freeze the design and code before sampling. Run the independent draw checks, replay all plans, decisions and tallies and check the elapsed cost. Reject a result with any discrepancy. Retain all unknowns. Keep these exploratory synthetic tests separate from the reserved count evaluation and from any future hardware validation.

## F077 · Why more time can break a tie

Suppose a true tie is observed with a stable residual of +0.05 on A and −0.05 on B throughout the science exposures. **The probability of falsely naming A tends to one as all exposures grow.** Reversing the shifts makes the rule name B in the limit. The uncertainty from counting falls with exposure while the residual remains. This result is specific to the fixed estimator with no allowance for background transfer error.

Write p(x) for the probability of a positive grouped count from a Gaussian background of width 2 centred at x. Let Φ and φ be the standard normal distribution and density. Grouping the outer left and inner right bands gives

    p(x) = Φ((−2−x)/2) + Φ((2−x)/2) − Φ(−x/2).
    p(−x) = 1 − p(x).

At a source fraction f the limiting signed source estimate on A is the true signed response plus 2(1−f)/f times the change in p. The total background rate has stayed the same, so the net denominator still gives the source rate. On B the change in p has opposite sign. For the two fractions 0.25 and 0.75 the background-to-source ratios are 3 and 1/3. In either assignment the bias in the estimator's difference B minus A is

    bias(x, d) = 2 (3 + 1/3) [p(x) − p(x+d)].

The [equal-contrast pair](ADAPTIVE-PILOT.md#what-the-instrument-sees) already differs in signed response by +0.001574802 because the source shifts differ. The two distinct orders start at ±0.047130475. Add the bias to each of those differences. The statistical term in the decision threshold vanishes as each exposure grows. The remaining margin is ±0.005637689664655.

| Centre x on A | Negative d at tie boundary | Positive d at tie boundary | Bias at −0.05 | Bias at +0.05 |
|---:|---:|---:|---:|---:|
| 0 | −0.025453 | +0.014339 | −0.014173 | +0.014173 |
| +0.1 | −0.025342 | +0.014244 | −0.014215 | +0.014298 |
| −0.1 | −0.025268 | +0.014267 | −0.014298 | +0.014215 |

There is only one crossing on each side. For |z| ≤ 0.15, twice the derivative of p(z) is φ(z/2) − φ(1+z/2) − φ(1−z/2), bounded above by φ(0) − 2φ(1.075) &lt; 0. Thus the bias increases with d. Its absolute value stays below 0.01430 on the stated range, too small to move either distinct pair inside the limiting margin. At a tie it can cross the margin. Strictly inside the two boundaries the limiting answer on a tie is unknown. Strictly outside, a false winner becomes arbitrarily likely. Equality needs its own fluctuation analysis. These limits give no guarantee at a finite exposure.

## F078 · How far the repeat held up

**At 105 minutes RatePair passed at zero and in both directions at 0.0025, 0.005 and 0.01. Both signs of 0.02 failed.** At 90 minutes even zero residual was inconclusive on fresh sessions. Neither sign of 0.0025 resolved the question, and both signs of 0.005 failed. This is a grid of fixed synthetic offsets. It does not certify a continuous tolerance or predict how often an instrument would drift that far.

![Under the same synthetic drift, 105 minutes clears the success target through 0.01 line SD. Both durations fail at 0.02.](figures/adaptive-transfer.svg)

Minimum correct includes unknowns in the denominator and takes the smaller value across all settings, distinct orders and signs at the indicated magnitude. The interval uses the minima of the simultaneous endpoints. Tie risk is the largest upper bound on naming a winner over the same settings and signs.

| Elapsed | Absolute residual | Minimum correct | Simultaneous interval | Tie risk upper bound | Status |
|---:|---:|---:|---:|---:|---|
| 90 min | 0 | 80.88% | 79.64–82.08% | 1.27% | Unresolved |
| 90 min | 0.0025 | 79.82% | 78.56–81.05% | 1.34% | Unresolved |
| 90 min | 0.005 | 78.05% | 76.75–79.32% | 1.58% | Excluded |
| 90 min | 0.01 | 75.07% | 73.72–76.40% | 1.76% | Excluded |
| 90 min | 0.02 | 67.77% | 66.31–69.20% | 2.54% | Excluded |
| 90 min | 0.05 | 43.08% | 41.56–44.62% | 8.56% | Excluded |
| 105 min | 0 | 87.12% | 86.05–88.13% | 1.24% | Pass |
| 105 min | 0.0025 | 85.78% | 84.67–86.84% | 1.35% | Pass |
| 105 min | 0.005 | 84.55% | 83.40–85.64% | 1.44% | Pass |
| 105 min | 0.01 | 81.50% | 80.28–82.68% | 1.71% | Pass |
| 105 min | 0.02 | 75.27% | 73.92–76.59% | 2.50% | Excluded |
| 105 min | 0.05 | 49.91% | 48.36–51.46% | 9.52% | Excluded |

[The full intervals](evidence/transfer-v1/intervals.csv) separate both signs and all settings. Every exclusion in the table has an upper bound on success below 80%. Upper bounds on choosing the wrong candidate stayed below 0.08% across all distinct pairs. At +0.05 the lower bounds on the **largest** winner rate on ties exceeded 6.90% at 90 minutes and 7.78% at 105. At −0.05 the corresponding intervals crossed 5% at both durations. Most misses on distinct pairs were abstentions.

**Why the zero-offset repeat matters.** The original [F074](ADAPTIVE-BUDGET.md#f074--the-first-supported-time-on-this-grid) RatePair result at 90 minutes had minimum correct 81.48% with lower bound 80.17%. On new sessions the smallest count was 13,252/16,384, with lower bound 79.64%. Both intervals permit 81%. The runs use different simultaneous families and different draws. Keep both records. A single barely passing grid point offers little margin for design changes.

**Decision.** Keep 105 minutes and the fixed rate rule as a reference case for testing a background monitor. Compare the residual **between** the blank and science exposures on each path, including changes in opposite directions and shared changes. Test any correction with its own time and noise costs. Use a hidden tie as well as both orders. The 0.01 and 0.02 examples are useful test inputs for this model. Real sensor specifications need a measured distribution and separate validation.

## Replay

The [frozen study](https://github.com/clickbytes/DFID/commit/9007635e2339bf2e67eaeccc31636cf9c5a1f47c) used the [same host and versions](ADAPTIVE-BUDGET.md#evidence-and-replay). From the repository root use the [pilot setup](ADAPTIVE-RESULTS.md#precision-and-replay) to set `lab`, `app` and `work` in the same shell.

```sh
python3 -B "$lab/transfer_audit.py"
dotnet "$app" transfer "$work/transfer"
python3 -B "$lab/transfer_audit.py" "$work/transfer" "$work/transfer-intervals.csv"
diff docs/evidence/transfer-v1/transfer.sha256 "$work/transfer/SHA256SUMS"
diff docs/evidence/transfer-v1/transfer.csv "$work/transfer/transfer.csv"
diff docs/evidence/transfer-v1/intervals.csv "$work/transfer-intervals.csv"
```

The deterministic check took 0.33 s. Simulation took 51.19 s and the audit including intervals took 5.38 s. The [checksums](evidence/transfer-v1/transfer.sha256) and [cell totals](evidence/transfer-v1/transfer.csv) cover 6,488,064 sessions. All plans and decisions matched. Maximum absolute standardised mean and variance errors were 4.1453 and 4.0503. An additional check used bisection and standard-library Gaussian probabilities for the six boundaries, counted outcomes at binary record offset 145 and verified all 660 intervals by binomial tails. All cases ran without protocol changes. The opened sessions are regression data.
