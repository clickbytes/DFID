# Adaptive observation pilot · development protocol

This synthetic study asks whether a learned scheduler makes more correct comparisons than a simpler schedule in **one hour including overheads**. It follows the [adaptive observation design](ADAPTIVE-OBSERVATION.md). All times are simulated. No hardware performance or astronomical validation follows from a pass.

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
