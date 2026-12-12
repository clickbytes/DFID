# Independent assessment of the observing policies

**Frozen question.** Does two-step Monte Carlo control improve the probability of choosing the closer of the [F059 candidates](SPECTRAL-RANK-CONTROL.md#when-the-correct-winner-changes-but-the-data-do-not) over the one-step policy while satisfying the ranking screen in a simulated hour?

## Freeze

Use the [development specification](ADAPTIVE-PILOT.md), [training output](evidence/adaptive-v1/policy.csv) and [comparator selection](ADAPTIVE-RESULTS.md#f067--does-the-second-decision-help) from 81a76ae. Check the policy SHA-256 `5b66e5fc5bc233b4b3168a630467e8b03434af6f2d7188583320b26f1d14c6e2` before generating counts. No fitting, changes to thresholds or replacement seeds are allowed on these data. Any follow-up policy needs a new assessment. Preserve all error and unknown outcomes.

- Compare MonteCarlo (fit0, penalty 4) to Myopic. Retain RatePair and Equal as secondary comparators. Generate the same full log of 31 policies for traceability. The other 27 are outside the confidence family.
- Use two independent blocks with phase names `assess` and `wide` in the [specified namespace](ADAPTIVE-PILOT.md#development-cells-and-random-numbers). Each block has the same 27 cells and 32,768 independent sessions per cell, indexed from zero. The first uses the original background width 2. The second uses width 3 with identical centre offsets, rates and source spectra. The wider background is a transfer check. Centred symmetric backgrounds give the same grouped vote probability at both widths. These seeds and measurements are independent of the reserved v0.5 count streams.
- Use the common simulated exposure prefixes, the frozen measured ranking rule and the same 3,600 s including overhead. Each session has a new pair of blank exposures. There is no cross-session calibration. Within each session all decisions share the original blanks. The unit of inference is the complete session.
- The sample size is fixed for precision and computational cost. At a success rate of 0.63, the standard deviation of an individual empirical rate is about 0.27 percentage points before multiple comparisons. A small gain may remain unresolved. Do not extend the run on the basis of its outcome.

## Endpoints and uncertainty

In each width and background setting, compare the two orders separately. Unknown is a missed decision for correct-rate scoring and is counted separately from a wrong choice. Score a tie by the probability of naming either winner. Assess all four policies across two widths, nine settings per width and five probabilities per setting (correct and wrong in each order plus a winner on the tie). This gives 360 probabilities.

For each of three directed comparisons (MonteCarlo minus Myopic, Myopic minus RatePair, RatePair minus Equal), count paired gains and losses on every unequal cell. A gain means only the first policy is correct. A loss means only the second is correct. This adds 3 × 36 × 2 = 216 probabilities. Use 0.025/576 per tail in Clopper–Pearson intervals, with endpoints zero and one for the empty tails. Under independent sessions the simultaneous coverage is at least 95% by the union bound. Policy decisions in a session can be dependent.

A paired gain in probability lies between the gain lower bound minus the loss upper bound and the gain upper bound minus the loss lower bound. For a setting, the change in the worse of two success probabilities lies between the smaller lower bound and the larger upper bound of the two order-specific changes. To see this, if every order improves by at least d then their minimum improves by at least d. The same argument applies to the upper bound. Report the observed difference of minima separately. The minimum over all 18 unequal cells in a block also obeys this argument.

**Adoption rule.** In every setting in both blocks require a lower bound of 80% correct on each order, upper bounds of 5% wrong on each order and 5% winners on the tie. For MonteCarlo also require a strictly positive lower bound for the gain over Myopic on the worse order in every setting. Do not use any observed difference of minima alone to claim superiority. If no policy passes, report which requirement failed and examine additional information or time. Evaluate a new design on fresh sessions.

## Negative control

Under F062, compare the F059 first, swapped and identical-state tie assignments with a left/right readout and no external registration. The two paths have source fraction 0.5, centred background and common right probability 0.5319134937672008. Use 8,192 coupled triples with phase `ambiguous` and cell index 0. Use the same random increments for the three assignments because the complete count laws coincide. Do not include them in the performance family.

Feed the counts to the frozen Monte Carlo scheduling rule as a test of the observation contract. Require identical plans for the three assignments. The estimator must abstain for the declared ambiguous readout. As a deliberate misuse control also log what the four-band estimator would have reported if the readout identity were lost. Report both counts. This tests the guard and action isolation. It cannot demonstrate that a learner discovers non-identifiability on its own.

## Replay audit

Archive the source revision, exact commands, policy and run hashes, all cell summaries and paired gain and loss counts. Preserve local raw inputs and actions with deterministic replay. Verify all recorded decisions and planned exposures from observations, all tallies and the predeclared draw diagnostics independently. Stop on a discrepancy, retain the original result and investigate. Keep the synthetic and physical conclusions separate.
