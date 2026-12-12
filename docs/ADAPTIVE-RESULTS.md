# How should the next exposure be chosen?

**Synthetic development evidence.** The [protocol](ADAPTIVE-PILOT.md) holds elapsed time at one hour. All settings include calibration. The [adaptive design](ADAPTIVE-OBSERVATION.md) asks whether another measurement changes the next choice. Start with the simpler schedules to see what the agent would have to improve.

## F064 · Paying for the background

The initial blank on each path lasts 537 seconds. The equal schedule spends 1,253 seconds on each region. The alternative gives 1,879.5 seconds to the path with the higher measured background and 626.5 to the other. The estimator subtracts the measured blank in both signed response and total rate.

| Source fractions A/B | Exposure split | Correct, worse ordering | Wrong, worse ordering | Winner on tie |
|---|---|---:|---:|---:|
| 50% / 50% | Equal | 3,685 / 4,096 (89.97%) | 0 | 28 / 4,096 (0.68%) |
| 50% / 50% | Higher background gets more | 3,509 / 4,096 (85.67%) | 0 | 34 / 4,096 (0.83%) |
| 75% / 25% | Equal | 1,919 / 4,096 (46.85%) | 0 | 49 / 4,096 (1.20%) |
| 75% / 25% | Higher background gets more | 2,070 / 4,096 (50.54%) | 0 | 52 / 4,096 (1.27%) |

Both backgrounds are centred here. Each ordering and the tie have 4,096 sessions. The table takes the smaller correct count and the larger wrong count across the two orders. Unknown is included in every denominator. With zero observed wrong choices on unequal pairs all remaining outcomes were unknown.

With equal backgrounds nearly every pair of blank counts still differs. Only 8 and 9 of 4,096 comparisons in the two orders measured an exact tie in the blank totals. Chasing those fluctuations makes the allocation unequal without reliable evidence for doing so. In the first ordering the change rescued 99 decisions and lost 246 previously correct decisions. With unequal backgrounds it rescued 334 and lost 186 in the first ordering. The two orderings can have different baselines, so paired changes should be read within each order.

**Decision.** Add a simple comparator that retains equal time when the two estimated rates are close. At 75% and 25% source fractions, a longer science exposure alone still leaves about half of comparisons unanswered. Include the option of measuring the blank again. These rates use a new estimator with measured background and random totals. The [F061 exact-share table](SPECTRAL-RANK-CONTROL.md#results-with-unequal-source-shares) used conditional totals and different cutoffs.

## F065 · The cost of assuming symmetry

Keep the 75% and 25% source fractions and the longer exposure on the path with higher measured background. Shift the **background** centres from zero to +0.1 and −0.1 observed line standard deviations. The source states stay fixed. In both settings the blank accurately represents its science background. Each row uses the same paired observations as the other estimators at that setting.

| Background | Estimator | Correct, worse ordering | Wrong, worse ordering | Winner on tie |
|---|---|---:|---:|---:|
| Centred | Estimate both blank rates | 50.54% | 0 | 1.27% |
| Centred | Assume symmetry, estimate total | 94.75% | 0 | 0.85% |
| Centred | Assume symmetry, exact source fractions | 95.07% | 0 | 0.83% |
| Centred | Assume symmetry and equal fractions | 0.00% | 30.62% | 97.56% |
| Shifted | Estimate both blank rates | 51.32% | 0 | 1.27% |
| Shifted | Assume symmetry, estimate total | 16.48% | 0 | 53.15% |
| Shifted | Assume symmetry, exact source fractions | 16.65% | 0 | 54.27% |

In the shifted case, assuming symmetry and measuring only the total produced 4,096 correct answers on one ordering and **675** on its reverse. It named a winner on **2,177** genuine ties. A single easy ordering can make the method look perfect. Supplying the exact source fractions did little to correct the missing spectral information.

**Decision.** Keep both observed blank rates for policy training. If independent calibration later supports symmetry to a quantified tolerance, test whether it is worth using that constraint. The stronger result in the centred case is conditional on the assumption. None of these diagnostics proves how a real background behaves.

## Precision and replay

These comparisons use the [full table](evidence/adaptive-v1/fixed.csv) from all 27 development cells. The [checksums](evidence/adaptive-v1/fixed.sha256) include the complete binary record, which can be regenerated locally. The first column maps to the [cell order](ADAPTIVE-PILOT.md#development-cells-and-random-numbers). For each setting there are two correct rates, two wrong rates and one winner rate on ties. Across 9 settings, 4 schedules and 4 estimators there are 720 such rates.

As an exploratory uncertainty check, use binomial Clopper–Pearson intervals with 0.025/720 per tail. Bonferroni coverage is at least 95% under independent sessions within each cell. Correlation between schedules does not invalidate this union bound. The 2,177/4,096 and 52/4,096 declarations on ties in F065 give intervals of 50.03–56.25% and 0.69–2.12% respectively. Even zero observed wrong choices allows up to 0.25% at this precision. These bounds cover repeated simulated draws under the specified model. They do not address model error.

Run from the repository root with .NET SDK 10.0.405, runtime 10.0.16 on Linux x64 and Python 3.13.5 with NumPy 2.2.4 and SciPy 1.15.3. The code at dbde9bb includes the protocol. On this host the fixed run took 1.16 s after build, the audit 0.52 s and a second run 1.19 s. Both output digests matched on repeat. All 110,592 sessions ran. Existing output directories were rejected.

```sh
set -eu
if [ -x sim/.dotnet/dotnet ]; then export PATH="$PWD/sim/.dotnet:$PATH"; fi
lab=tools/AdaptivePilot
dotnet build "$lab" -c Release
app="$lab/bin/Release/net10.0/AdaptivePilot.dll"
dotnet "$app" check
mkdir -p "$lab/runs"
work=$(mktemp -d "$lab/runs/replay.XXXXXXXX")
dotnet "$app" fixed "$work/fixed"
python3 -B "$lab/audit.py" "$work/fixed"
diff docs/evidence/adaptive-v1/fixed.sha256 "$work/fixed/SHA256SUMS"
diff docs/evidence/adaptive-v1/fixed.csv "$work/fixed/fixed.csv"
```

The [Python audit](../tools/AdaptivePilot/audit.py) independently integrates the bands and checks 3,888 individual Poisson quantiles. It recomputes all 1,769,472 outcomes from the recorded exposures and compares all 432 tallies. The maximum absolute standardised mean and variance errors across the 972 increment distributions were 3.2506 and 3.3829. All checks passed. The fixed binary file is in cell then session order. Each row stores 18 pairs of little-endian 32-bit positive and negative cumulative counts in protocol order followed by 16 one-byte decisions (unknown 0, A 1, B 2) in CSV order.

## Training record

The [learning specification](ADAPTIVE-PILOT.md#learning-specification-1) and C# trainer were fixed at f676b12 before fitting. Three independent training replicates used 221,184 sessions each. The two penalty variants reused the first replicate. The [policy table](evidence/adaptive-v1/policy.csv) stores all 1,497 visit counts and reward sums, including the simpler policies. All state and action pairs were visited. The primary Monte Carlo table has 442,368 updates with at least 104 visits per entry. The [training digests](evidence/adaptive-v1/train.sha256) include the complete transcripts. A second fit reproduced all four hashes. No cells were dropped.

The [policy audit](../tools/AdaptivePilot/policy_audit.py) reconstructed the training observations, state indices, random actions and greedy choices from the earlier sessions in order. It regenerated rewards from the final comparison in each episode. All entries matched. The maximum absolute standardised mean and variance errors across replicates were 3.8124 and 3.4791. The check rejected a truncated policy before creating a comparison directory. The training binary records iterate over session index then cell. Each contains the 18 pairs of cumulative counts followed by five bytes per learner (first state, first action, second state, second action, decision). The first replicate stores the primary learner and penalty 1 and 12 variants in order. Each other replicate stores one learner.

On the same host as the fixed replay the fits took 6.86 s and 6.82 s. The full audit took 3.98 s. Use a current checkout with the audit and run after the [setup above](#precision-and-replay), keeping the same working directory and shell variables.

```sh
dotnet "$app" train "$work/train"
python3 -B "$lab/policy_audit.py" "$work/train"
diff docs/evidence/adaptive-v1/train.sha256 "$work/train/SHA256SUMS"
diff docs/evidence/adaptive-v1/policy.csv "$work/train/policy.csv"
```

## F066 · What the simpler policies learned

**Selection data.** The 27 separate cells put both rate-based allocation and learning on the same recorded inputs. The learned split chose equal time if the blank rates were close and otherwise spent more time on the higher background. It made exactly the same choices as RateSplit on all 110,592 sessions.

After the two initial science exposures, RatePair made one more science measurement on each path for similar backgrounds. When the measured blank rates differed by more than 12.5 events/s it spent **both remaining slots on the brighter background path**, one on the blank and one on the region. LearnedPair chose the reverse order in all 73,728 sessions with unequal levels. Variance also changed the order relative to RatePair in 92,238 sessions. Neither changed any final decision. With stationary independent increments coupled by cumulative exposure and equal overheads, action order alone cannot improve a result computed on the same totals. The observation can matter when a policy changes the final allocation in response to it.

## F067 · Does the second decision help?

**Selection data.** Out of 26 comparators, Myopic had the highest minimum correct rate across the 18 unequal cells while satisfying the observed error limits. It maximises the immediate training reward conditional on the observed state. The Monte Carlo learner credits both actions with the final reward. Both use the same measured estimator. The screen selects a comparator even when all methods fall short of the desired accuracy.

| Policy | Minimum correct | Mean correct | Maximum wrong | Maximum winner on tie |
|---|---:|---:|---:|---:|
| Equal, best fixed four-exposure split | 46.66% | 62.01% | 0% | 1.68% |
| Fixed01, best fixed six-exposure pair | 46.56% | 62.00% | 0% | 1.68% |
| RateSplit or LearnedSplit | 49.68% | 64.39% | 0.02% | 1.64% |
| RatePair, LearnedPair or Variance | 62.33% | 72.23% | 0% | 1.42% |
| Myopic | 62.92% | 72.77% | 0% | 1.61% |
| MonteCarlo | 62.52% | 72.14% | 0% | 1.59% |
| MonteCarlo with penalty 1 | 62.89% | 72.72% | 0% | 1.61% |
| MonteCarlo with penalty 12 | 62.52% | 72.15% | 0% | 1.51% |
| Independent training replicate 1 | 62.84% | 72.64% | 0% | 1.64% |
| Independent training replicate 2 | 62.79% | 72.65% | 0% | 1.64% |

The minimum counts on 4,096 sessions were 2,577 for Myopic and 2,561 for MonteCarlo. The 0.39 percentage point difference compares minima that occurred in different cells. They chose different ordered actions in 54,469 sessions but the final decisions differed in only 1,868. The mean is uniform over the 18 distinct-pair cells. Errors on ties take the maximum across the nine tie cells. All comparisons retain unknown outcomes.

**Decision.** Freeze Myopic as the primary comparator and keep the original MonteCarlo policy. Include RatePair and Equal to separate the value of measuring a background again from the value of learning. No selection result counts as an independent performance claim. The exploratory comparison does not yet support replacing a simple rule with reinforcement learning.

### Selection replay

The policy and selection code were frozen at b472291. The [complete table](evidence/adaptive-v1/select.csv) includes all schedules and the number of sessions using each plan. Each binary row contains the 18 exposure pairs as in the fixed comparison and then two bytes per policy, plan and answer in CSV order. A plan number from 0 to 15 is four times the first action plus the second action. Numbers 16 to 18 mean equal time, A longer and B longer. The [selection hashes](evidence/adaptive-v1/select.sha256) include the policy identifier. On the same host the run took 1.61 s and the audit 0.92 s. All 3,428,352 plans and decisions and all 837 aggregates matched. Maximum absolute standardised mean and variance errors were 3.1567 and 3.4288. All sessions ran.

After the [training replay](#training-record), run the following from the repository root. The summary script was added after the selection run.

```sh
dotnet "$app" select "$work/train/policy.csv" "$work/select"
python3 -B "$lab/policy_audit.py" "$work/select"
python3 -B "$lab/compare.py" "$work/select"
diff docs/evidence/adaptive-v1/select.sha256 "$work/select/SHA256SUMS"
diff docs/evidence/adaptive-v1/select.csv "$work/select/select.csv"
```
