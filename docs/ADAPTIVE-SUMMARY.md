# Adaptive observation results and handoff

**Decision on 12 December 2026.** Keep the simple background rule (`RatePair`) and the one-step planner (`Myopic`) as benchmarks. The evidence does not support adopting the tested Monte Carlo policy. The next experiment should measure whether the background changes between calibration and observation, and what it costs to detect that change.

[Findings at the reviewed revision](https://github.com/clickbytes/DFID/blob/b96f9122169adae12a122a8074fe0a4edb064356/FINDINGS.md) · [Study design](ADAPTIVE-OBSERVATION.md) · [Recorded counts and decisions](../releases/adaptive-data-v1/README.md) · [Replay guide](../tools/AdaptivePilot/README.md) · [Next experiment](NEXT-RESEARCH.md#next-test-of-background-transfer)

## What the simulator asked

Two regions differ in how much a pair of sources contributes to their light. Which region is closer to a known template? The scheduler can spend time observing a region or measuring its background alone, called a blank. The same estimator uses the collected counts to answer A, B or unknown. The primary training rule rewards a correct winner with +1, a false winner with −4 and unknown with 0. Only the scorer uses the true ordering.

The [ranking screen](ADAPTIVE-ASSESSMENT.md#endpoints-and-uncertainty) requires at least 80% correct and at most 5% wrong in each ordering, plus at most 5% declarations on true ties. An unknown on a distinct pair counts as a missed decision. Each study reports simultaneous 95% bounds for its own comparisons. Every result below concerns a synthetic single-feature comparison with a known reference.

## Results at one simulated hour

The original background width was twice the observed source line standard deviation. The table shows the lowest correct rate across 18 distinct-pair cases with that width. Each case had 32,768 sessions. The four schedules shared the same potential observations within a session and paid for all exposures.

| Schedule | How it chooses | Minimum correct | Simultaneous lower bound |
|---|---|---:|---:|
| Equal | Divide the science time equally after measuring both backgrounds | 47.29% | 46.20% |
| RatePair | Use the measured blank rates to allocate both remaining exposures | 62.42% | 61.37% |
| Myopic | Choose each action by its estimated immediate reward | 63.29% | 62.24% |
| MonteCarlo | Learn both action values from the terminal reward | 62.73% | 61.67% |

The [paired assessment](ADAPTIVE-RESULTS.md#f069--should-we-use-monte-carlo-control) compared the policies in nine settings at each of two background widths. The simultaneous bounds favoured Myopic over MonteCarlo in 17 of 18 settings. The remaining comparison was unresolved. Each method sometimes abstained. The apparent gap between the table minima alone cannot establish superiority because those minima can come from different cases.

Three controls explain the decision at 75% and 25% source fractions.

- **What to measure.** Replacing one 624-second science exposure with a blank improved the lower success rate across the two orders by [11.56–12.04 percentage points](FEEDBACK-PILOT.md#f072--isolating-the-value-of-the-extra-blank). Both schedules paid the same overheads.
- **When to choose.** In a separate comparison, using the fifth reading to choose the sixth improved that rate by [0.25–0.31 points](FEEDBACK-PILOT.md#f071--what-the-final-observation-changed). Five of the six settings had a strictly positive lower bound. The two comparisons use different controls. Their gains cannot be added.
- **What any scheduler could achieve here.** Even counting every session in which any of the [19 allowed schedules](FEEDBACK-PILOT.md#f073--a-limit-for-all-19-schedules) gave the correct answer, all 12 difficult distinct-pair cases had upper bounds below 76.86%. The limit depends on the fixed estimator, action set and stationary count model.

## Why calibration comes next

With exact background transfer, [90 minutes passed on the first grid](ADAPTIVE-BUDGET.md#f074--the-first-supported-time-on-this-grid). On fresh sessions, RatePair at 90 minutes gave a minimum of 80.88% with a simultaneous interval of 79.64–82.08%. That repeat was inconclusive. At 105 minutes, the rule passed all tested opposite shifts through 0.01 of one source line standard deviation and failed at 0.02. These discrete test inputs do not establish a hardware tolerance.

![The 105-minute RatePair rule meets the target at an offset of 0.01 but misses at 0.02. The 90-minute repeat is inconclusive at zero offset.](figures/adaptive-transfer.svg)

A persistent calibration error can survive after counting noise becomes small. On the specified tie, opposite background shifts of 0.05 can drive the [probability of a false winner toward one](ADAPTIVE-TRANSFER.md#f077--why-more-time-can-break-a-tie). A useful new action would measure the background present during the science observation. Compare it with an ordinary blank and an exact-correction diagnostic. Charge for lost light, time and read noise before training a policy to request it.

## Evidence map

The seven rows total **16,515,072 simulated sessions**. A session supplies one set of potential observations for several policies. Training reuses some sessions for alternative penalties and for the matched planner. Replays, policy decisions and reused training sessions do not add to the total.

| Stage | Session calculation | Sessions | Record |
|---|---:|---:|---|
| Fixed estimators and allocations | 27 × 4,096 | 110,592 | [F064–F065](ADAPTIVE-RESULTS.md#f064--paying-for-the-background) · [Tallies](evidence/adaptive-v1/fixed.csv) |
| Three training runs | 3 × 27 × 8,192 | 663,552 | [Training record](ADAPTIVE-RESULTS.md#training-record) · [Policy](evidence/adaptive-v1/policy.csv) · [Planning tables](evidence/feedback-v1/planning.csv) |
| Comparator selection | 27 × 4,096 | 110,592 | [F066–F067](ADAPTIVE-RESULTS.md#f066--what-the-simpler-policies-learned) · [Tallies](evidence/adaptive-v1/select.csv) |
| Original and wider backgrounds | 2 × 27 × 32,768 | 1,769,472 | [F068–F069](ADAPTIVE-RESULTS.md#f068--the-value-of-repeating-a-blank) · [Intervals](evidence/adaptive-v1/intervals.csv) |
| Matched feedback | 63 × 32,768 | 2,064,384 | [F071–F073](FEEDBACK-PILOT.md#results-from-the-matched-test) · [Intervals](evidence/feedback-v1/intervals.csv) |
| Time, count rates and drift | 18 × 18 × 16,384 | 5,308,416 | [F074–F076](ADAPTIVE-BUDGET.md) · [Intervals](evidence/budget-v1/intervals.csv) |
| Residual background shifts | 22 × 18 × 16,384 | 6,488,064 | [F077–F078](ADAPTIVE-TRANSFER.md) · [Intervals](evidence/transfer-v1/intervals.csv) |

Two checks sit outside this count. [F063](COUNT-DEVELOPMENT.md#independent-net-replay) reproduced 80,000 development records and 40,000 paired decisions in both traversal orders. [F070](ADAPTIVE-RESULTS.md#f070--readout-identity) tested 8,192 coupled triples with indistinguishable counts. The guard returned unknown in every case. Losing the readout identity produced 68 winner declarations per assignment.

## Reproduce and resume

From the repository root with .NET 10 on PATH, inspect one gain and one loss from feedback. The [example output](evidence/feedback-v1/examples.txt) includes all eight policies. [How to read the decisions](FEEDBACK-PILOT.md#watch-the-last-choice-change)

```sh
dotnet run --project tools/AdaptivePilot -c Release -- trace 9 177
dotnet run --project tools/AdaptivePilot -c Release -- trace 9 294
```

To inspect the saved records, [download one study or all four](../releases/adaptive-data-v1/README.md). The data guide includes the binary layouts and an example that recomputes the background transfer intervals from recorded counts.

To regenerate the data, follow the [environment and storage instructions](../tools/AdaptivePilot/README.md) and run `./tools/AdaptivePilot/verify.sh full` from the repository root. The command writes about 2.5 GiB of local output. Git stores the compact evidence and hashes.

On 12 December 2026 two checkouts without submodules reproduced all eight manifests, the CSV summaries and four interval tables. The run at [f407ff9](https://github.com/clickbytes/DFID/commit/f407ff9e0c11e289aac67f56463ede5ef87d3e2a) took 3 min 25 s. At the [data release revision](https://github.com/clickbytes/DFID/commit/0efe981476ff0bcd5a01bcc89b2a88f53d72b844) the first process was interrupted. A restart from the beginning with a fresh output directory completed in 3 min 20 s. These times measure replay on one development host. The exposure durations are simulated.

All opened cases are regression evidence. Freeze fresh streams and the [monitor comparison](NEXT-RESEARCH.md#next-test-of-background-transfer) before another assessment. The [main simulator milestone](VIRTUAL-INSTRUMENT-PLAN.md#first-implementation-milestone) still requires its own count export and review. The reserved v0.5 evaluation streams remain unopened. No physical instrument or astronomical observation was tested.
