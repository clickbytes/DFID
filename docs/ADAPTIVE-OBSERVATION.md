# Can reinforcement learning improve an observing schedule?

**Use reinforcement learning to choose the next exposure.** A separate estimator chooses A, B or unknown. Only the simulator knows which region really is closer to the template and scores the episode after it ends. In the [one-hour pilot](ADAPTIVE-RESULTS.md#f069--should-we-use-monte-carlo-control) the tested Monte Carlo scheduler fell behind a simpler one-step planner. Keep the planner and the measured-rate rule as baselines.

[Watch two decisions in the console](../tools/AdaptivePilot/README.md#watch-one-session) · [Run the full study](../tools/AdaptivePilot/README.md) · [Pilot protocol](ADAPTIVE-PILOT.md)

| Step | What is visible | What happens |
|---|---|---|
| Start a session | Two measured backgrounds and one exposure of each region | The instrument retains hidden source fractions, true order and potential readings. |
| Choose exposure five | Measured rates and the estimated separation relative to noise | Pick region A, region B, blank A or blank B. |
| Choose exposure six | Updated rates and separation, plus the previous action | Choose again. A matched control locks this choice before reading exposure five. |
| Decide | All paid observations | A fixed rule declares a winner only when the estimated difference exceeds its uncertainty margin. |
| Score in simulation | Final answer and true order | A correct winner earns +1, a false winner −4 and unknown 0. Only training sessions update the policy. |

The [matched test](FEEDBACK-PILOT.md#f071--what-the-final-observation-changed) found some benefit from seeing the fifth result but no supported advantage from planning two steps ahead. In difficult cases the [available schedules](FEEDBACK-PILOT.md#f073--a-limit-for-all-19-schedules) could not reach the one-hour target. [The 105-minute plan passed only at the smaller tested shifts](ADAPTIVE-TRANSFER.md). The next useful question is whether an extra measurement can reveal a change in the background early enough to improve the final choice.

The studies below use a standalone research console and the [independent development check](COUNT-DEVELOPMENT.md#independent-net-replay). The [main simulator replay](VIRTUAL-INSTRUMENT-PLAN.md#first-implementation-milestone) is a separate open milestone.

## Analytical control before training

**Question.** How often must a policy obtain a measurement that can distinguish the [F059 assignments](SPECTRAL-RANK-CONTROL.md#when-the-correct-winner-changes-but-the-data-do-not) to reach 80% correct on each ordering while declaring a winner on at most 5% of ties?

Use the two opposite orderings and the indistinguishable tie from F059 at revision 0915b97. Start each session with the same visible information. Allow arbitrary randomised scheduling, including early stopping. Until a potentially distinguishing action, require identical conditional laws for every visible response under all three assignments given the same observation history and action. This includes timing, failures and metadata. Independent two-bin increments at matched rates satisfy this condition. Extra measurements that reveal the shift can break it.

Derive an upper bound on the smaller of the two unconditional success probabilities. Check it at action probabilities of 0, 1/2 and 1 and solve for the necessary probability at the proposed target. A bound that improves on F059 at zero, or exceeds one, fails the control. This is a calculation with no seed, training data or held-out trials.

### A limit on adaptive schedules

**F062 · Analytical bound.** Let q be the probability that a session reaches at least one potentially distinguishing measurement. Before the first such measurement, the three assignments have identical distributions of visible histories. At each step the same policy therefore has the same distribution of next actions. The next ordinary response again has the same conditional law. By induction q is common to all three assignments, even if the policy stops at different times on different histories.

Let a and b be the **unconditional** probabilities of naming A and B respectively on paths that never obtain a distinguishing measurement. Both probabilities are common to all three assignments. Under the tie, a + b ≤ 0.05. Also a + b ≤ 1 − q. Even granting perfect decisions on every other path, success on the two orderings is at most q + a and q + b respectively. Thus

    lower of the two success rates ≤ q + min(0.05, 1 − q) / 2.

| Sessions reaching a potentially distinguishing measurement | Ceiling on the worse success rate |
|---:|---:|
| 0% | 2.5% |
| 50% | 52.5% |
| 77.5% | 80% |
| 100% | 100% |

**At least 77.5% of sessions must reach such a measurement** to have any chance of passing both orderings. If the estimator always returns unknown without that measurement, at least 80% must reach it. These are necessary conditions for this specific three-case control. They say nothing about how many photons will suffice after the action. Each session counts once regardless of how much time it spends on that measurement.

An agent that can only repeat the ambiguous two-bin measurement has q = 0. Test for leaks if it reliably beats the bound. A four-band measurement can separate the [specified pair](SPECTRAL-RANK-CONTROL.md#results-with-equal-source-shares), but retaining only the original left and right totals discards the needed evidence. A blank exposure can help estimate dilution in F061 while giving no information about the independent line shifts in F059. Design the action set around the ambiguity in each control.

**Arithmetic check.** From the repository root at base 0915b97 run the block with `python3 -` on standard input (Python 3.13.5, about 0.02 s). All 401 grid points passed. The outputs were `[0.025, 0.525, 1.0]` and `0.775`. This checks the probability accounting. The argument above establishes the continuous bound.

```python
# q, a and b are counts of probability units out of 400.
# Optimistically allow perfect decisions on the distinguishing branch.
def ceiling(q):
    return q + min(20, 400-q)/2

for q in range(401):
    best = max(q + min(a,b) for a in range(21) for b in range(21)
               if a+b <= min(20,400-q))
    assert 0 <= ceiling(q)-best <= 0.5  # Discrete grid rounds down.
    assert ceiling(q) <= 400
print([ceiling(q)/400 for q in (0,200,400)])
print(min(q for q in range(401) if ceiling(q) >= 320)/400)
```

## From one allocation to two decisions

Use the [one-hour example](NEXT-RESEARCH.md#next-decision-after-the-count-replay) with four bands, equal science rates and a five-second overhead per exposure. Begin with two 537 s blank exposures, one per path. This spends 1,084 s and leaves 2,516 s. All durations below are illustrative. Deduct any additional switching, readout and online planning delays from live time.

| Test | Choices after the blanks | Reason to run it |
|---|---|---|
| One decision | Choose science times A/B of 1,253/1,253 s, 626.5/1,879.5 s or 1,879.5/626.5 s. Two overheads consume the remaining 10 s. | Compare equal time, the longer exposure on the higher measured background and a learned choice given the two blanks. |
| Two decisions | Use four slots of 624 s live plus 5 s overhead each. First observe A and B once each. Choose slot three, inspect its result, then choose slot four. Each choice can measure A, B, blank A or blank B. | The first choice changes the evidence available for the second. Select the best of the 16 fixed action sequences on development data. Compare against it and a one-step planner. |

With only one decision the problem is a contextual bandit if only the selected schedule's reward is observed. In simulation we can instead run all three alternatives on separate copies of the same starting scene during training and estimate expected reward per action. Vary background levels and exchange paths independently of the true winner. If a single fixed allocation wins across those conditions, keep it.

The second test is a small partially observable decision process. For example, a noisy estimate of the background on B could make another blank on B valuable. If that exposure settles the background uncertainty, the last slot might be better spent collecting light from B. A one-step planner scores the expected utility of deciding immediately after each candidate action, using a predictive model fitted to training sessions. A reinforcement learning policy can value a measurement for how it improves the **following choice**. Compare both to the best four-exposure schedule too. The two extra reads cost ten seconds even before any extra read noise.

## How to train and test

1. **Separate responsibilities in the proposed .NET CLI.** The simulator owns hidden contrasts, shifts, detector parameters and random streams. A scheduler sees elapsed time, actions, measured band counts, calibration uncertainty and available actions. Give it no truth, seeds, scenario identifiers or future draws. A separate frozen estimator uses the resulting data to rank the candidates. Only the scorer sees the true answer.
2. **Train a small policy first.** On training sessions explore allowed actions, initially at random. Group observed histories by decision number, previous action, estimated background fractions and uncertainty in the contrast difference. Keep a visit count and mean final reward for each group and action. After each episode update both chosen actions with the terminal reward. Mix exploration with the action of highest mean reward during training. Freeze the groups, policy and fallback for unseen groups before evaluation. This is approximate Monte Carlo control. Coarse summaries may discard useful history.
3. **Value decisions explicitly.** As an initial training preference use +1 for a correct winner, −4 for a wrong winner or any winner on a tie, and 0 for unknown. Use no intermediate confidence reward. The hard one-hour clock prices exposures. Compare error rates separately since the reward alone cannot enforce the limits. Define the training mixture and test sensitivity to the penalty before locking the policy.
4. **Account for adaptive sampling.** A fixed final time still allows data-dependent exposure counts. Reusing the fixed-count thresholds from F060 would need a new proof. For the finite stationary model, one option is to bound each action's rate and band probabilities simultaneously across all reachable sample lengths, then propagate those bounds through the ranking. Check the assumptions on fresh sessions and treat shared calibrations jointly. Require a separate argument for drift or early stopping.
5. **Evaluate on new sessions.** Keep training, policy selection and evaluation sessions disjoint. Reserve new streams independently of the count replication. Pair policies on the same scenes and calibration conditions. Include both orderings, true ties, unequal backgrounds, changed background shapes and the F062 two-bin control. For every run log the policy version, action history, costs, observable inputs, outcome and separate scoring record. Freeze the inference rule, comparison family, session counts and uncertainty method before evaluation.

**Decision.** On the identifiable test cases apply the [ranking screen](NEXT-RESEARCH.md#next-decision-after-the-count-replay) with simultaneous 95% bounds, at least 80% correct and at most 5% wrong in each ordering, plus at most 5% winners on ties. Count unknowns as missed decisions on distinct pairs. For the ambiguous control require unknown. Retain the learned policy only if it passes those checks and a paired lower confidence bound on the improvement in the worse ordering over the strongest preselected baseline exceeds zero at equal elapsed cost. Report per-case results and the costs of training and inference. Otherwise keep the simpler policy or revisit the measurement if none passes.

## Method references

[Foster et al. (2021)](https://proceedings.mlr.press/v139/foster21a.html) learn a mapping from past measurements to future experimental choices. [Blau et al. (2022)](https://proceedings.mlr.press/v162/blau22a.html) study reinforcement learning for sequential design with discrete and continuous actions. DFID would score the final ranking directly. [Howard et al.](https://arxiv.org/abs/1810.08240) give a framework for time-uniform inference under explicit assumptions. None of these papers establishes performance for DFID. F062 is derived above from the DFID control.
