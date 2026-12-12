# What is the last observation worth?

**Second synthetic pilot.** [F069](ADAPTIVE-RESULTS.md#f069--should-we-use-monte-carlo-control) found that the first Monte Carlo policy missed the accuracy target. That comparison changed both the planning horizon and how many actions the learner could try per training scene. This study separates two questions. Does using the penultimate reading improve the final allocation? Does choosing the first action for its eventual return help when the training algorithm has access to every simulated continuation?

## Matched learning experiment

Keep the [one-hour observation model, measured estimator, action costs, state bins and reward](ADAPTIVE-PILOT.md). The simulator may replay all actions on training data. Each tested policy sees only its own observed counts at inference. Use only the original fit0 training sessions from f676b12. The previous selection and assessment data motivated the questions. They cannot validate any new policy.

1. On sessions 0–4,095 in every training cell, try all 16 continuations. For each of the 48 possible second-decision states learn the terminal mean reward for each of the four final actions. Save the best action per state. Use the same tie rule as in [pilot 1](ADAPTIVE-PILOT.md#candidate-policies).
2. On sessions 4,096–8,191, try each first action. For each of the 12 initial states, estimate its expected terminal reward using the already learned last action at the observed next state. Separately estimate the reward for stopping after the first action. Also estimate reward for each of the 16 action pairs committed to before receiving either new reading.
3. Freeze the resulting tables, the earlier RatePair, Myopic and MonteCarlo policies, and the evaluation protocol in Git before opening fresh streams. Verify the table counts and returns with the independent fit0 records. Reject any unvisited state or action. Fit no new parameters on test cases.

| Schedule | First of the two decisions | Last decision |
|---|---|---|
| Lookahead | Highest expected final reward from step 2 | From the step 1 table using the new observation |
| Locked | **Same first action** as Lookahead | Highest mean reward conditional on the initial state and this action, committed before seeing its result |
| Immediate | Highest expected reward if deciding after one additional observation | Same step 1 table as Lookahead |
| OpenLoop | Pair with highest expected reward for the initial observed state | Use the second action in that pair |

This is finite-horizon tabular control by backward induction on simulated episodes. Coarse state summaries can lose information. The second-stage fit uses the average distribution of histories visited in training and may not transfer to states reached by a different first policy. There is no optimality claim. The first two policies isolate access to new information at matched first actions. The Lookahead and Immediate comparison changes the first action objective with identical training data and continuation policy. OpenLoop can choose another first action.

## Questions to settle before deployment

- Test on the original fractions, on intermediate levels and near the rate threshold. Include true ties and both candidate orders. A gain in one group cannot compensate for a failure in another.
- Record how often Lookahead and Locked take different final actions, how often their rankings change and whether those changes help. Count both gains and losses.
- Compute a deliberately optimistic bound. On a given test scene the allowed schedules produce only 19 possible terminal observations (three fixed splits and sixteen pairs). Even a policy with the truth and every future draw cannot succeed when none of those observations leads the frozen estimator to the correct choice. Report the probability that **any** plan succeeds as a ceiling. It ignores false declarations on ties. It is an upper bound for these schedules and this estimator only.

Use new independent sessions, a paired uncertainty budget and the original error and success limits. Require a supported positive change over Locked for a feedback claim, and over Immediate for a planning-horizon claim. Predeclare settings and multiplicity before the assessment. The first pilot remains frozen.

## Training record

Training reused the earlier development draws. At base b3aef32, trainer source `Planning.cs` with SHA-256 `f1fea00344df0112c2e43036bce2e9b43b11b1dfe1375208bf21558f17995775` regenerated the fit0 sessions. The [tables](evidence/feedback-v1/planning.csv) and [checksum](evidence/feedback-v1/planning.sha256) were identical across runs of 1.99 and 1.93 s. An independent Python audit using the saved fit0 exposures took 1.35 s and agreed on all 480 entries. The smallest training count was 4,379 on a final action and 4,433 on an initial action. No cases were dropped. The first actions preferred by Lookahead and Immediate differ in four of twelve initial states. These are learned choices. Their consequences need fresh draws.

From the repository root continue the [first training replay](ADAPTIVE-RESULTS.md#training-record) in the same shell and environment with the current checkout.

```sh
dotnet "$app" plan "$work/planning"
python3 -B "$lab/feedback_audit.py" "$work/planning" "$work/train"
diff docs/evidence/feedback-v1/planning.sha256 "$work/planning/SHA256SUMS"
diff docs/evidence/feedback-v1/planning.csv "$work/planning/planning.csv"
```

## Frozen assessment design

Use the model and recorded policy digest from [pilot 1](ADAPTIVE-ASSESSMENT.md), with the original background width 2. Add the independently checked planning table with SHA-256 `8d4a2d95fc66f21ec393444cbe18dd4f7ff96270960a3e87284305f5d67a353c`. Do not change any policy, penalty, cutoff or state bin on the following evaluation data.

- Use phase `feedback`, cells 0 to 62 and 32,768 sessions per cell. Use the same hash counter layout, grouped Poisson draws and coupled prefixes. The outer loop takes A's source fraction in the order 0.5, 0.75, 0.25, 0.6, 0.4, 0.5625, 0.4375. B gets the complementary fraction. Nest the three background offsets then the three orderings as in the [development cells](ADAPTIVE-PILOT.md#development-cells-and-random-numbers). The first nine settings match the training grid. The next six interpolate between the training levels. In the last six the true background-rate difference has magnitude 12.5 events/s, exactly the boundary of the coarse state grouping.
- Compare Lookahead, Locked, Immediate and OpenLoop with the original RatePair, Myopic and MonteCarlo. Add ScienceOnly as an eighth control. It follows RatePair in group 0. When the measured blank rates differ by more than 12.5 events/s it spends both extra slots on science on the higher-background path. This replaces just one blank by a science observation at the same overhead and duration. All eight methods use six exposures.
- Score the same 5 rates in each of 21 settings for each policy. For each of 42 distinct-pair cells count paired gains and losses for Lookahead against Locked, Immediate, OpenLoop and Myopic, and RatePair against ScienceOnly. Count sessions with at least one correct schedule among all 19 possibilities in each of those 42 cells. The resulting confidence family contains 840 + 420 + 42 = 1,302 probabilities. Use the [same two-sided construction](ADAPTIVE-ASSESSMENT.md#endpoints-and-uncertainty) with 0.025/1,302 per tail. The reported counts of changed actions and decisions are descriptive.
- Require the 80% correct, 5% wrong and 5% tie criteria in every setting with simultaneous bounds. Require strictly positive lower bounds on the worse-order gain over Locked and Immediate in every setting for general feedback and horizon claims respectively. For adoption also require that Lookahead beats Myopic on that criterion. A sign supported only in some settings applies only there. If the upper bound on the optimistic ceiling falls below 80% in any cell, no policy in this finite schedule family can meet the target there under this estimator. A higher ceiling does not establish feasibility.

Before interpreting a result, check the exact frozen policy inputs, all schedules and decisions, all first-action matches between Lookahead and Locked, the ceiling and tally counts and the [draw diagnostics](ADAPTIVE-PILOT.md#acceptance-for-the-fixed-replay). A failed check triggers review on the same recorded inputs. The earlier assessment is never pooled into this sample.

## Results from the matched test

### F071 · What the final observation changed

On 1,376,256 distinct-pair sessions, Lookahead and Locked chose the same first action by design. Access to the next reading changed the last action 375,166 times and the final answer 6,665 times. There were 3,867 gains and 2,798 losses. These are counts of paired changes over the tested mixture of cases. The decision below uses simultaneous bounds per setting.

| Source fractions, either order | Settings | Range of observed gains in worse-order success over Locked | Settings with positive lower bound |
|---|---:|---:|---:|
| 50% and 50% | 3 | +0.02 to +0.06 points | 0 |
| 75% and 25% | 6 | +0.25 to +0.31 points | 5 |
| 60% and 40% | 6 | −0.13 to +0.20 points | 0 |
| 56.25% and 43.75% | 6 | −0.09 to +0.05 points | 0 |

Lookahead also improved on OpenLoop in five settings with simultaneous bounds. No setting supported a positive gain over Immediate or the original Myopic. The matched test finds a small benefit from access to the next reading in some conditions. It does not show a general advantage from planning two steps ahead.

### Watch the last choice change

Run [these two console examples](../tools/AdaptivePilot/README.md#watch-one-session) to see all eight schedules. In cell 9, A is closer to the template. The source accounts for 75% of A's light and 25% of B's. Both backgrounds are centred. After two blanks and one measurement of each region there are two exposures left. Lookahead reads the fifth exposure before committing the sixth. Locked commits both at once.

| Session | Shared fifth exposure | Last choice with feedback | Last choice if locked |
|---|---|---|---|
| 177 | Region B | Background A. The final gap is 0.062965 against a margin of 0.049876. A wins. | Background B. The gap is 0.031752 against 0.042272. Unknown. |
| 294 | Background A | Background B. The gap is 0.042300 against 0.049731. Unknown. | Region A. The gap is 0.071016 against 0.055343. A wins. |

These are the first gain and first loss in this cell, selected after the experiment for illustration. The [full comparison](#f071--what-the-final-observation-changed) includes all unchanged decisions and both directions of change. The [replay output](evidence/feedback-v1/examples.txt) also shows where simpler policies reached the same answer.

### F072 · Isolating the value of the extra blank

RatePair and ScienceOnly have the same number of reads, initial exposures and overhead. When the measured blank rates differ by more than 12.5 events/s, they differ in just one decision. RatePair uses a 624 s slot to measure the background on the brighter background path. ScienceOnly measures that region instead.

| Source fractions, either order | Observed gain in worse-order success | Positive lower bounds |
|---|---:|---:|
| 50% and 50% | 0 points | 0 / 3 |
| 75% and 25% | +11.56 to +12.04 points | 6 / 6 |
| 60% and 40% | +4.57 to +4.97 points | 6 / 6 |
| 56.25% and 43.75% | +1.48 to +1.68 points | 6 / 6 |

This comparison isolates a particular change in allocation under stationary conditions. The [first assessment](ADAPTIVE-RESULTS.md#f068--the-value-of-repeating-a-blank) also changed the number of exposures and the split between paths. Those effects should not all be attributed to the additional blank.

### F073 · A limit for all 19 schedules

**With 75% and 25% source fractions, even choosing after seeing all outcomes would miss 80%.** In the 12 distinct-pair cells at those fractions, the share with any correct plan was 75.35–75.89%. The largest simultaneous upper bound was 76.851% (rounded up). For example, on setting 7 with B closer, only 24,866 out of 32,768 sessions had any schedule returning the correct winner. On the other 7,902 sessions changing only the choice among these schedules cannot help.

For every coupled observation history, success of any feasible scheduler implies that at least one of the recorded terminal decisions is correct. The frequency of that event bounds what a scheduler can achieve in this model, including schedules selected using the intermediate readings. This argument depends on stationary independent increments, the frozen estimator and the specified action menu. It does not bound all possible instruments, estimators or observation times.

All eight tested policies cleared the joint success and error criteria in the other 15 settings. All failed in the six settings with 75% and 25% source fractions. The largest upper bounds on wrong decisions and on winners on ties were below 0.034% and 1.69% respectively. The missed decisions reflect abstention. For the six difficult settings, the [resource study](ADAPTIVE-BUDGET.md) compares longer observation with collecting more science or background counts.

## Assessment replay and evidence

The [committed assessment](https://github.com/clickbytes/DFID/commit/863c526e56a1fc6dae7cf44cd43b0b24a5b656a7) used the same environment as pilot 1. The [cell outcomes](evidence/feedback-v1/feedback.csv), [paired counts and intervals](evidence/feedback-v1/intervals.csv) and [checksums](evidence/feedback-v1/feedback.sha256) cover all settings. Setting k contains cells 3k, 3k+1 and 3k+2. The raw binary layout is 18 cumulative count pairs as in [pilot 1](ADAPTIVE-RESULTS.md#precision-and-replay), eight pairs of plan and result bytes in CSV order, then one byte for any correct schedule on a distinct pair. Tie rows have a zero placeholder for that last flag.

The .NET run took 18.16 s. The Python audit took 9.93 s and checked every one of the 16,515,072 scheduled decisions across 2,064,384 sessions. Maximum absolute standardised mean and variance errors were 4.3368 and 3.5730. All cases ran. The report took 0.68 s. A second check recomputed all 1,302 elementary probabilities from binary offsets and checked interval endpoints against inverse beta functions to 1e−12. These sessions are now available for regression.

After the [training replay](#training-record), run from the repository root.

```sh
dotnet "$app" feedback "$work/train/policy.csv" "$work/planning/planning.csv" "$work/feedback"
python3 -B "$lab/feedback_audit.py" "$work/feedback"
python3 -B "$lab/feedback_report.py" "$work/feedback" "$work/feedback-intervals.csv"
diff docs/evidence/feedback-v1/feedback.sha256 "$work/feedback/SHA256SUMS"
diff docs/evidence/feedback-v1/intervals.csv "$work/feedback-intervals.csv"
```
