# Replaying the adaptive observation experiments

The [one-hour study](../../docs/ADAPTIVE-RESULTS.md) compares a learned scheduler with simpler ways of allocating a fixed observing budget. A separate [feedback test](../../docs/FEEDBACK-PILOT.md) isolates the effect of seeing the penultimate exposure. The [resource study](../../docs/ADAPTIVE-BUDGET.md) varies elapsed time, count rates and background transfer. The [stability test](../../docs/ADAPTIVE-TRANSFER.md) asks when a true tie becomes a false win. All scenes are synthetic. This standalone console project has no dependency on the main simulator, submodules or external data.

From the repository root on Linux, use Bash, GNU coreutils, Python 3.11 or later and .NET 10. The script uses `sim/.dotnet/dotnet` if installed, otherwise `dotnet` on PATH.

```sh
./tools/AdaptivePilot/verify.sh quick
./tools/AdaptivePilot/verify.sh full
```

- **Quick** builds the project, checks invariants and regenerates the first 110,592 fixed-schedule sessions. It checks the full binary digest and the published CSV. Allow about 20 MiB for the run.
- **Full** includes quick, the [eight count streams](../../docs/COUNT-DEVELOPMENT.md#independent-net-replay), training, selection, assessment, feedback, budget and transfer experiments. It also recomputes decisions from recorded counts in Python. Use Python with assertions enabled, NumPy and SciPy. Allow 3 GiB of free space per run. It compares all eight manifests, the associated files and the four interval tables byte for byte.

The reference environment is Linux x64, .NET SDK 10.0.405, runtime 10.0.16, Python 3.13.5, NumPy 2.2.4 and SciPy 1.15.3. Other numerical library versions can change the last digits of interval endpoints. Investigate any difference before changing expected outputs. No packages are installed by the script.

Every invocation prints a fresh directory under `tools/AdaptivePilot/runs/`. It retains the raw transcripts there for inspection. The [pilot](../../docs/evidence/adaptive-v1/), [feedback](../../docs/evidence/feedback-v1/), [budget](../../docs/evidence/budget-v1/) and [transfer](../../docs/evidence/transfer-v1/) evidence directories contain the portable summaries and expected hashes. Replays use opened regression cases. They cannot provide another independent test or open the reserved v0.5 evaluation streams.

To regenerate the [transfer figure](../../docs/figures/adaptive-transfer.svg) from its published CSV using only the Python standard library, run `python3 tools/AdaptivePilot/transfer_figure.py` and capture standard output. The quick check compares that output with the published SVG.

## Where a decision comes from

| Responsibility | Entry points |
|---|---|
| Generate potential observations in the simulator | [Draws](Draws.cs), [Instrument](Instrument.cs) |
| Hold measurements and rank A, B or unknown | [Observations](Observations.cs) |
| Select the next exposure using visible data | [Policies](Policies.cs) |
| Fit action values or a two-step planner on training sessions | [Training](Training.cs), [Planning](Planning.cs) |
| Compare schedules, including controls | [Fixed](FixedStudy.cs), [Assessment](Comparison.cs), [Ambiguity](AmbiguityControl.cs), [Feedback](FeedbackStudy.cs), [Budget](BudgetStudy.cs), [Transfer](TransferStudy.cs) |
| Check the model, actions, results and intervals independently | [Fixed audit](audit.py), [Policy audit](policy_audit.py), [Comparison](compare.py), [Feedback audit](feedback_audit.py), [Feedback intervals](feedback_report.py), [Budget audit](budget_audit.py), [Transfer audit](transfer_audit.py) |

See the [protocol](../../docs/ADAPTIVE-PILOT.md) for action definitions, costs, state and reward. A trained policy can choose an exposure. Only the fixed estimator can declare a winner.
