# Which resource could close the gap to 80%?

**Synthetic design study.** The [19-schedule ceiling](FEEDBACK-PILOT.md#f073--a-limit-for-all-19-schedules) motivated a change in measurement resources. At a fixed one-hour budget, would more usable counts on the blank help as much as more counts on the science path? How much more time would the original setup need on the tested grid? Could the conclusion survive imperfect transfer of the blank?

## Frozen design

Use the [same two source states, tie and four-band estimator](ADAPTIVE-PILOT.md#fixed-estimator) and the [frozen six-exposure plans](FEEDBACK-PILOT.md#frozen-assessment-design) from 9a6b77a. Use RatePair, Myopic, MonteCarlo and Lookahead with their unchanged fit0 and planning tables. Each method sees its own observations. Compare only the difficult cells 9–26, with 75% and 25% source fractions in both path assignments, all three original width-2 background settings and both orderings plus a tie.

Each condition has 16,384 sessions per cell. Use independent [namespace](ADAPTIVE-PILOT.md#development-cells-and-random-numbers) phases `budget0` to `budget17` in order with the original cell numbers 9 to 26. The potential histories are paired across policies **within** a condition. Different conditions have different draws. All conditions use six sequential exposures with 5 s overhead each. Keep the 2.2 multiplier, transfer convention and readout guard unchanged. Treat the first two blanks, two initial science exposures and both optional reads as one session.

| Phase indices | Change relative to one hour | Physical interpretation in the model |
|---|---|---|
| 0–9 | Elapsed minutes 60, 65, 70, 75, 80, 85, 90, 95, 100, 105 | Multiply every live duration by (elapsed seconds − 30)/3,570. Rates stay fixed. |
| 10–12 | One hour, science multipliers 1.5, 2 and 3 | More events from both sources and background while observing a region. Blank rates stay fixed. |
| 13–15 | One hour, blank multipliers 1.5, 2 and 3 | More calibration counts with known transfer. Science rates stay fixed. |
| 16–17 | 90 minutes, opposite residual centre offsets of ±0.05 line SD | Shift the background during science exposures by +0.05 on A and −0.05 on B, then exchange these signs in the other condition. The measured blank remains unchanged. |

For a count multiplier multiply the Poisson mean by that factor. Use the same factor on the effective seconds supplied for rate estimation, so the estimator receives counts per unit of nominal collection. This assumes exactly known conversion factors and unchanged spectral response. For the time sweep both the effective and elapsed exposure durations increase, with overheads held fixed. In this stationary model multiplying **both** event rates by the same factor within one hour gives the same count law as multiplying all live durations by that factor. A factor on only one measurement type does not have that equivalence. There is no model here for the price of extra sensitivity or for a specific sensor.

## Acceptance

For each policy in each condition inspect all 12 distinct-pair cells and all six ties. Require simultaneous lower bounds of at least 80% correct, upper bounds of at most 5% wrong and upper bounds of at most 5% winners on ties. Use Clopper–Pearson intervals allocating 0.025/(18 × 4 × 30) to each tail for 2,160 probabilities. Report unknown outcomes and all failed settings. Report the first tested duration and the first tested single-path count multiplier satisfying every criterion. A success bracket refers only to the grid. A missed threshold is unresolved unless a bound excludes it. Do not select or refit a policy from this test. The shift cases are a separate transfer stress test and must be reported even if 90 minutes misses the unshifted target.

Freeze protocol and code before generating new draws. Reuse the [draw diagnostics](ADAPTIVE-PILOT.md#acceptance-for-the-fixed-replay) with the first two, middle and last sessions in every cell. Require independent replay of the policy decisions, elapsed costs, tables and intervals. Preserve hashes of complete exposures and traces. Keep opened cases for regression only.

## F074 · The first supported time on this grid

**90 minutes was the first tested duration at which all four schedules cleared the ranking screen in all six difficult settings.** This assumes that the measured blank remains representative. Minimum correct means the smallest of the 12 distinct-pair success rates per policy. Bounds cover all 2,160 rates simultaneously under the frozen model.

| Policy | Minimum correct at 60 min | At 85 min | At 90 min | Lower bound at 90 min | Largest upper bound on a winner on ties at 90 min |
|---|---:|---:|---:|---:|---:|
| RatePair | 62.48% | 78.50% | 81.48% | 80.17% | 1.37% |
| Myopic | 63.31% | 79.13% | 82.01% | 80.72% | 1.67% |
| MonteCarlo | 62.96% | 78.78% | 81.70% | 80.39% | 1.55% |
| Lookahead | 63.36% | 79.13% | 82.09% | 80.80% | 1.67% |

At 85 minutes the RatePair upper bound on minimum correct was 79.84%. The other three intervals crossed 80%. All four passed at 90, 95, 100 and 105 minutes. The five-minute grid cannot establish a minimum time. The 90-minute result represents 5,370 live seconds versus 3,570 at one hour. In this count model the same mean counts correspond to about 1.504 times the usable rate on **both** science and blank exposures at one hour.

## F075 · Which counts to increase

At a fixed hour the extra counts were applied to one exposure type at a time. Values below are minimum correct percentages, including unknowns in the denominator.

| Extra usable rate | RatePair | Myopic | MonteCarlo | Lookahead |
|---|---:|---:|---:|---:|
| Science ×1.5 | 72.53% | 73.41% | 72.67% | 73.41% |
| Science ×2 | 78.38% | 78.97% | 78.45% | 79.04% |
| Science ×3 | 84.72% | 85.18% | 84.39% | 85.19% |
| Blank ×1.5 | 69.87% | 70.61% | 70.17% | 70.61% |
| Blank ×2 | 73.16% | 73.90% | 73.52% | 73.89% |
| Blank ×3 | 77.54% | 78.10% | 77.91% | 78.10% |

Only the tripled science rate cleared all limits for every policy. At triple blank rate even the largest upper bound on minimum correct was below 79.46%. This complements [F072](FEEDBACK-PILOT.md#f072--isolating-the-value-of-the-extra-blank). Spending **one** slot on a blank helped substantially. With that allocation in place, increasing only blank sensitivity still left uncertainty from the science exposure. These conditional multipliers do not price a camera or a change in optics.

## F076 · What if the background changes?

At 90 minutes a +0.05 line SD shift of the science background on A and −0.05 on B dropped minimum correct to 42.44–43.77% across the four policies. Reversing the shifts gave 42.94–44.21%. For the first direction the largest winner rate on ties for Myopic was 8.61% with simultaneous interval 7.71–9.57%. For the reverse direction it was 5.73% with interval 4.99–6.53%. That second interval crosses the 5% threshold. Both directions clearly fail the success requirement.

**Decision.** Test transfer between background and science measurements. Longer exposure reduced counting uncertainty when the assumed transfer held. None of the frozen schedulers corrected the imposed systematic offset. These are separate synthetic conditions. A measured drift distribution, overheads, throughput, read noise and repeatability would be needed before applying the numbers to an instrument.

In the [fresh RatePair test](ADAPTIVE-TRANSFER.md#f078--how-far-the-repeat-held-up), 90 minutes at zero residual was inconclusive. The 105-minute plan passed the tested offsets through ±0.01 line SD and failed at ±0.02.

## Evidence and replay

[Raw tallies](evidence/budget-v1/budget.csv) · [Intervals](evidence/budget-v1/intervals.csv) · [Checksums](evidence/budget-v1/budget.sha256)

The [frozen study](https://github.com/clickbytes/DFID/commit/f9f080dca2a27b43396111a23000f939c248179c) ran on .NET 10.0.16 with SDK 10.0.405, Python 3.13.5, NumPy 2.2.4 and SciPy 1.15.3 on Linux x64. Elapsed host time was 43.89 s for simulation and 12.95 s for audit and intervals. All 5,308,416 sessions and 21,233,664 decisions ran and agreed with the independent audit. Maximum absolute standardised mean and variance errors were 4.0387 and 3.8276. A second check used direct binary offsets and binomial tails for all 2,160 rates. No settings were omitted. These are now regression draws.

The binary file uses phase, cell and session order. Each record stores the 18 cumulative count pairs from [the fixed study](ADAPTIVE-RESULTS.md#precision-and-replay), then the four pairs of plan and result bytes in CSV order. For interval setting j, use cells 9 + 3j through 11 + 3j. From the repository root continue the [planning replay](FEEDBACK-PILOT.md#training-record) in the same shell.

```sh
dotnet "$app" budget "$work/train/policy.csv" "$work/planning/planning.csv" "$work/budget"
python3 -B "$lab/budget_audit.py" "$work/budget" "$work/budget-intervals.csv"
diff docs/evidence/budget-v1/budget.sha256 "$work/budget/SHA256SUMS"
diff docs/evidence/budget-v1/intervals.csv "$work/budget-intervals.csv"
```
