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
