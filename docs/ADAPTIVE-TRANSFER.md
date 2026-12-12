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
