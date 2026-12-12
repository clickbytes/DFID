# Adaptive observation pilot · development protocol

This synthetic study asks whether a learned scheduler makes more correct comparisons than a simpler schedule in **one hour including overheads**. It follows the [adaptive observation design](ADAPTIVE-OBSERVATION.md). All times are simulated. No hardware performance or astronomical validation follows from a pass.

[Fixed-time results and replay](ADAPTIVE-RESULTS.md) · [Standalone .NET research checker](../tools/AdaptivePilot)

## Sequence and controls

1. Reproduce the [development count records](COUNT-DEVELOPMENT.md#independent-net-replay) independently in .NET. Require all eight record hashes, every signed decision, the four boundary checks, the aggregation controls and traversal invariance before using the scheduling results. The reserved count evaluation is a separate study and is excluded here.
2. Run the fixed-time comparisons before fitting a policy. Test the scoring rule on true ties, both candidate orders and a swapped background. A right/left-only observer on the [ambiguous F059 pair](SPECTRAL-RANK-CONTROL.md#when-the-correct-winner-changes-but-the-data-do-not) must be allowed to return unknown. Verify that changing hidden truth without changing the observation cannot change the actions or the estimate.
3. Fit the one-decision and two-decision schedulers on simulated training sessions. Shortlist baselines on separate development sessions. Before any independent assessment, freeze the protocol, scoring code, policy parameters, baselines, session counts, error allocation and random streams in Git. A reused assessment is regression evidence. Keep the v0.5 count streams separate throughout.

## What the instrument sees

Use the F059 source states (contrast 0.125 with positive shift, 0.25 with negative shift), their exchange and a tie at 0.125 with opposite shifts. The known reference has contrast zero. Source spectra have Gaussian lines at ±1 observed line standard deviation, with shift magnitude 0.0879266850015402 in the same units. Keep the four bands split at −2, 0 and 2. Compare matched support at one epoch.

Use independent Poisson arrivals at 100 events/s per science path and stationary background. On each path a blank has only the background at its original rate. Rates and spectral shapes transfer exactly between blank and science in the primary model. No clipping, read noise or drift during a session. The source fraction is hidden. Include fractions (0.50, 0.50), (0.75, 0.25) and (0.25, 0.75) for A and B. Vary this independently of the closer candidate. Use a centred Gaussian background of width 2. Also check backgrounds with an offset between paths. Charge every calibration exposure.

Use the [F060 grouping](SPECTRAL-RANK-CONTROL.md#a-positive-control-using-the-outer-channels) for each exposure. A positive event lies in the outer left or inner right band. All other events are negative. Only these two **grouped** counts are needed per exposure. They differ from the original left/right counts. With fixed rates their independent Poisson means are time multiplied by the corresponding component rates. Store which grouping was used.

## Time and comparisons

| Schedule | Initial calibration | Science and optional slots | Elapsed |
|---|---|---|---:|
| Equal, A-long, B-long | Two 537 s blanks | 1,253 s each, or 1,879.5 and 626.5 s in either order | 3,600 s |
| Higher measured background gets more time | Same | Choose the longer path from the measured rates. Split equally if tied. | 3,600 s |
| Learned allocation | Same | Choose one of the three fixed splits using only the two blanks. | 3,600 s |
| Two decisions | Same | 624 s on A, 624 s on B, then two 624 s slots chosen in sequence | 3,600 s |

Each exposure costs another 5 s, already included in elapsed time. The six-exposure plan spends 10 s more on overhead. Assume policy execution fits within that overhead and report host costs separately. The optional actions are science A, science B, blank A and blank B. Evaluate all 16 fixed action pairs. Include a one-step policy that uses current readings and estimated action value. For the learned scheduler the first action receives the same terminal reward as the second. Use +1 for a correct winner, −4 for a wrong winner or any winner on a tie, and zero otherwise. Unknown always stays in the denominator. The estimator is identical across schedulers in the same comparison.

## Decision rule

Compare correct and wrong probabilities on both orderings and the chance of naming any winner on the tie. Report unknown separately. The [screen](NEXT-RESEARCH.md#next-decision-after-the-count-replay) requires simultaneous 95% bounds supporting at least 80% correct, at most 5% wrong and at most 5% winners on ties for designated identifiable cases. Retain the learned scheduler only with a positive lower bound on its gain over the strongest preselected comparator in the worse ordering at matched elapsed cost. Failure to clear a bound leaves the claim unsupported. Training reward alone cannot select a deployment policy.

This development protocol defines the question and timing. Freeze the estimator and split details before their respective runs. Report all deviations, negative controls and unresolved cases in the study record.

## Development specification 1

Use a standalone .NET research checker. Its scope is an exploratory comparison with the F063 regression as a prerequisite. It does not change the main simulator, consume reserved count labels or satisfy its delivery gate.

### Fixed estimator

For each path let S and D denote science total and signed difference (positive minus negative) divided by science seconds s. Let B and E be the corresponding blank rates over b seconds. Use the pooled rates after repeated exposures. Estimate the signed source response m = (D − E)/(S − B). A nonpositive source rate, missing exposure or an estimate outside [−1, 1] returns unknown. The response is proportional to contrast up to the [bounded registration error](SPECTRAL-RANK-CONTROL.md#a-positive-control-using-the-outer-channels).

For rate pair (R, J) and duration t write

    v(R, J, t, m) = ((1 + m²) R − 2m J) / t
    V = (v(S, D, s, m) + v(B, E, b, m)) / (S − B)²

This is first-order variance propagation for the ratio with independent Poisson channels. It accounts for the covariance between total and signed counts in each exposure. For a known symmetric blank replace E by zero and the blank variance term by m² B / b, since only its total estimates a nuisance parameter. Include this as a sensitivity check even when symmetry is violated. For an ideal known source fraction f and symmetric background use m = D/(S f) with variance (1 − (D/S)²)/(s S f²). Also apply this diagnostic incorrectly at f = 0.5 to both paths. Neither diagnostic supplies information to the scheduler.

Choose the smaller response only when the absolute response difference exceeds

    0.005637689664655 + 2.2 sqrt(V_A + V_B).

Otherwise return unknown. The additive term bounds the difference in signed response due to shifts up to 0.1 in the F060 model. Each signed source response differs from the midpoint slope times contrast by at most half the response width. The factor 2.2 is a fixed exploratory preference. This rule gives **no nominal coverage guarantee** after adaptive sampling. Evaluate the complete frozen procedure on independent sessions. Treat the symmetric model as a diagnostic and the model estimating both blank rates as primary.

### Development cells and random numbers

Use three ordered source-fraction pairs in the order listed above. For each use centred backgrounds and offsets (+0.1, −0.1) and (−0.1, +0.1) on paths A and B at width 2. For each setting compare A closer, B closer and an equal-contrast pair, giving 27 cells. Use 4,096 independent simulated sessions per cell in the fixed comparison. The development stream namespace is `dfid-schedule/1|fixed|cell`, with cell numbered from zero in the nested order just given, last index varying fastest. Use independent namespaces for numerical checks, training and subsequent selection.

For each session draw independent Poisson increments for each path. The six science increments end at 624, 626.5, 1,248, 1,253, 1,872 and 1,879.5 seconds of accumulated live time. The three blank increments end at 537, 1,161 and 1,785 s. Use prefixes so schedules share identical readings at matching live times. This coupling assumes stationary arrivals and no read noise. Materialise the potential counts outside the scheduler. Reveal only the selected exposure prefixes. Preserve uncertainty from reusing the two initial blanks.

Take SHA-256 of the UTF-8 namespace and append an unsigned 64-bit little-endian counter to that 32-byte key. Hash again. Use four little-endian 64-bit words per digest, taking the high 53 bits of each divided by 2⁵³. Use nine digest blocks per session starting at counter 9 times the zero-based session index. In path order A then B take positive and negative science increments, followed by positive and negative blank increments, interleaved by exposure. Invert a tabulated Poisson CDF using weights recursively calculated from the mode. Check against independent probabilities and sample moments before interpreting the schedules.

### Fixed comparison record

Retain every cell including misses and failures. Compare equal time, both fixed unequal splits and the measured-background rule under all four estimators. Report the worse ordering for each background setting, the largest wrong rate and the tie rate. Exact-share corrections are only well specified in the centred cells. Inspect individual paired results before fixing a learning experiment. The frozen training and assessment designs will have their own records.

### Acceptance for the fixed replay

Use namespace `check` for arithmetic checks and `independent` for the stream isolation check. Before interpreting the fixed study require the original F063 replay, the .NET checks and exact agreement with a second implementation on every decision and tally. Compare SciPy inverse-CDF counts for sessions 0, 1, 2,048 and 4,095 in each cell. For every cell and increment inspect mean and unbiased variance, standardised by their Poisson sampling standard deviations. Investigate any absolute score of 5.5 or larger. These are diagnostics for implementation errors. They cannot establish independence.

## Learning specification 1

Use the measured estimator above for every policy. A session is an episode. Only the simulator and post-decision scorer have access to true source fractions, true order and potential future observations. A policy receives blank counts before any science allocation, or the exposed cumulative counts at a slot boundary. Scores are computed on the final observations. There is no optional early stopping in this pilot.

### Candidate policies

Group the two measured blank rates by their difference, in events per second. Within 12.5 of each other use group 0. Above that difference use group 1 if A has the higher background and group 2 if B has the higher background. This development threshold is one quarter of the simulated unequal-rate gap. The strong separation between the three training conditions is a limitation. For the six-exposure plans, compute the absolute difference in response divided by its estimated standard deviation, and group it into [0,1), [1,2), [2,3), and [3,∞). Use the lowest group for invalid inputs. Use current blank rates after a repeat.

| Policy | Input and decision |
|---|---|
| Equal, LongA, LongB, HigherBackground | The four fixed-study schedules |
| RateSplit | Use equal time in group 0 and the higher-background rule otherwise |
| LearnedSplit | Choose among the three allocations by average training reward in the initial background group |
| Fixed00 to Fixed33 | All 16 pairs of actions in time order. Indices 0 to 3 mean science A, science B, blank A and blank B. |
| RatePair | For group 0 add science A then B. Otherwise add a blank and a science exposure on the higher-background path. |
| LearnedPair | Choose the pair with highest mean training return for the initial background group before using any science observations |
| Variance | At each step choose the largest predicted reduction of response variance. For a component with current duration t and variance contribution v use v × 624/(t + 624), holding estimated rates and response fixed. |
| Myopic | Fit the mean immediate reward of each action if the comparison ended after that action. Choose the largest estimate again on the final slot. |
| MonteCarlo | Explore during training and update both selected actions with the realised terminal reward. Use the highest mean reward in each observed state at evaluation. |

The two successive decisions use 60 table rows indexed by (previous action or none, background group, standardised difference group). Include the stage via the previous action. One-step values use all four possible actions after each training prefix, including all possible first actions. The learned split and pair use all three or sixteen alternatives respectively on copies of the training scene. The Monte Carlo learner sees only its two chosen actions and their terminal reward. All learned choices maximise the mean among visited actions, breaking ties by lowest action index. For a completely unseen state fall back to Variance, or the corresponding rate rule for a single decision. Keep visits and reward sums.

### Training and selection

For each of three training replicates use 8,192 sessions per cell, cycling through cells 0 to 26 for every session index. Namespaces use phase `fit0`, `fit1` or `fit2`. For exploration use the corresponding phase with `-actions` appended and the same cell index, drawing one block per session. In action order use a pair of uniforms for each step, the first for exploration and the second for a uniform action. Explore with probability 1 for the first 1,024 sessions per cell, 0.4 for the next 3,072 and 0.1 for the final 4,096. Use an undiscounted return. Penalise a mistake by 4 and additionally retrain the Monte Carlo learner with penalties 1 and 12 on fit0, using the same potential observations and exploration uniforms. These two alternatives and replicates 1 and 2 are sensitivity checks. Retain the original fit0 policy with penalty 4 for assessment, even if a different variant looks better.

Use independent `select` streams with 4,096 sessions for each of the same 27 cells. Include all policies above, all Monte Carlo checks, and all three source orders. Keep the highest **minimum success rate across the 18 ordered cells** among the 26 baseline policies with observed wrong and tie-winner rates at most 5% in every relevant cell. Resolve ties by the order in the table then ascending action index. This picks a demanding comparator even if all policies miss 80%. Report the best fixed four-exposure and fixed six-exposure choices separately. A failure at selection does not license a lower assessment threshold.

Use strict session separation. Reject altered tables or mismatched manifests. Verify choices and tally every session independently using the stored exposures and policy tables. Compare repeated training outputs before freezing the assessment. The training procedures share sessions, so comparisons among training variants are descriptive. The [separate assessment](ADAPTIVE-ASSESSMENT.md) assigns fresh streams after selection.
