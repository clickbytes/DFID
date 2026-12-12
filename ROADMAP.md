# DFID roadmap

**Can we find regions of other galaxies that resemble the neighbourhood of the Sun?** To compare them fairly, we need to know which differences come from the regions themselves and which come from the way we observe them.

**We are here — testing the measurement in software.** The console simulator has completed its first three series of synthetic studies. A [Python development replay](docs/COUNT-DEVELOPMENT.md) checked four spectral examples against 128 million synthetic detections. A [standalone .NET check](docs/COUNT-DEVELOPMENT.md#independent-net-replay) reproduced every record. The next software milestone is to reproduce the same counts in the main console simulator before running independent evaluation trials. [Current results](docs/V04-RESULTS.md) · [Count check](docs/NEXT-RESEARCH.md#independent-count-check)

## What we are looking for

Imagine two patches of sky with the same total brightness. In one patch, two sources contribute equally. In the other, one supplies 62.5% of the light and the other 37.5%. A single brightness reading gives the same answer for both. Splitting light by wavelength can reveal the difference if the sources have distinct spectral features.

Now move the wavelength scale slightly on just one exposure. Two identical patches can appear different. Our immediate question is **how small a real difference can we distinguish from that measurement error, in a given observing time?**

## First result in numbers

![The target-only shift raises false alarms to 15.49%. A real change is detected 76.51% of the time.](docs/figures/spectral-development.svg)

With 10,000 synthetic comparisons per case, shifting only the target spectrum produced **1,549 false alarms**. With both spectra aligned there were 473. The test detected 7,651 of 10,000 real changes in the simulated mixtures. That falls short of our target of 8,000. [How to read the uncertainty bars](docs/COUNT-DEVELOPMENT.md#what-the-rates-support)

## What to do next

**Can we choose the closer region, and can we tell when the data leave us guessing?** In a [one-feature example](docs/SPECTRAL-RANK-CONTROL.md), two regions look identical to a simple detector even when we swap which one is closer to the template. Keeping four wavelength bands separates that pair under ideal conditions. Background light can still reverse the choice.

1. **Check the main simulator.** Reproduce the [eight development streams and 40,000 paired decisions](docs/COUNT-DEVELOPMENT.md) in the .NET console. Review the sampling path before running fresh evaluation trials. A faithful replay should reproduce even the false alarms.
2. **Check how well the background measurement transfers.** Simulate a way to monitor the background during an observation. Charge for its time and noise. Repeat the test with both candidate orders and a true tie. [Next experiment](docs/NEXT-RESEARCH.md#next-test-of-background-transfer)
3. **Decide whether another choice is worth learning.** Give the scheduler an action only if it can reveal something useful. Compare an early commitment, a one-step choice and a learned sequence at the same cost. [How to test it](docs/ADAPTIVE-OBSERVATION.md)

## What did the scheduler learn?

[Read the results and evidence map](docs/ADAPTIVE-SUMMARY.md) · [Run the console examples](tools/AdaptivePilot/README.md#watch-one-session)

Imagine having two exposures left and a faint region nearly hidden by background light. Should we use both exposures on the region, or spend one measuring the background alone? A background-only exposure is called a **blank**. When the sources supplied 75% and 25% of the light in the two regions, replacing one 624-second observation with a blank improved the lower of the two success rates by [11.56–12.04 percentage points](docs/FEEDBACK-PILOT.md#f072--isolating-the-value-of-the-extra-blank).

Letting the software change the last exposure after seeing the previous one gave a much smaller gain, about 0.3 points in those cases. The tested Monte Carlo reinforcement learning policy trailed the one-step planner in [17 of 18 settings](docs/ADAPTIVE-RESULTS.md#f069--should-we-use-monte-carlo-control). Even a choice made with hindsight among [all 19 schedules](docs/FEEDBACK-PILOT.md#f073--a-limit-for-all-19-schedules) could not reach 80% in the difficult cases at one hour with the same estimator. [Watch a choice help and another hurt](docs/FEEDBACK-PILOT.md#watch-the-last-choice-change).

### What changes with more time?

![Minimum correct rankings at 90 and 105 minutes as the background moves between exposures. At a shift of 0.02 line standard deviations both schedules miss 80%.](docs/figures/adaptive-transfer.svg)

In a new test, **105 minutes** gave the simple rule enough time to pass the tested shifts through 0.01 of a source line's standard deviation. At 0.02 it failed. Even with stable background, 90 minutes [passed once](docs/ADAPTIVE-BUDGET.md#f074--the-first-supported-time-on-this-grid) and [was inconclusive on repeat](docs/ADAPTIVE-TRANSFER.md#f078--how-far-the-repeat-held-up). These are simulated comparisons of one property with a known reference. A camera decision still needs measured drift, noise and throughput.

## From a simulated sky to an astronomical comparison

| Stage | Question | Evidence needed to move forward | Status |
|---|---|---|---|
| 1. Test the limits | Can different scenes give us the same data? | Pairs of known scenes that produce identical measurements, plus controls that can be distinguished | Demonstrated for selected [synthetic cases](FINDINGS.md#reconstruction-and-comparison) |
| 2. Simulate an instrument | Which differences survive blur, background light and detector noise? | A graph of the smallest detectable difference against observing time for each setting | [Model forecasts](docs/SPECTRAL-FORECASTS.md) available · [v0.5 plan](docs/VIRTUAL-INSTRUMENT-PLAN.md) |
| 3. Check a camera | Does the model predict a new measurement after we set up the equipment again? | Measured noise, wavelength drift and results from mixtures hidden from the analysis | [Two-session pilot](docs/SPECTRAL-BENCH-PROTOCOL.md#first-runnable-pilot) designed |
| 4. Test reliability | How often does the chosen setting miss a difference or invent one? | Independent trials with uncertainty bounds on both rates | [Validation design](docs/SPECTRAL-BENCH-PROTOCOL.md#planning-the-number-of-independent-trials) ready for pilot inputs |
| 5. Try real observations | Do results hold across galaxies, instruments and sky conditions? | Eligible observations, matched resolution and a test on galaxies excluded from tuning | Data review can start now. [M31 candidate blocked](docs/ARCHIVE.md) |
| 6. Compare environments | Which regions resemble the Solar neighbourhood, and which properties drive that conclusion? | A ranked comparison that shows uncertainty, missing measurements and sensitivity to assumptions | [Synthetic ranking controls](docs/FINGERPRINT-EVIDENCE-PLAN.md) available |
| 7. Study change over time | How much could the ranking change between the time the light left and a shared comparison date? | A range of model predictions that includes uncertainty in how each region evolves | [Synthetic time study](docs/EPOCH-UNCERTAINTY-RESULTS.md) available |

**Computing in parallel.** We can measure memory use and execution time on the existing CPU workloads now. Once the measurement passes its accuracy tests, replay the same workload on candidate systems and include data transfer time. Choose hardware only when it preserves the scientific result and resolves a measured bottleneck. [Machine studies](FINDINGS.md#archived-controls-and-machine-results)

A [worked example](docs/SOURCE-CONTRAST-BOUNDS.md#breaking-the-ambiguity-with-a-central-wavelength-band) shows why the choice of measurements matters. Two mixtures look identical when we count photons to the left and right of a wavelength. Counting how many land near the centre can separate those cases if source and background photons fall there at different rates. The bench needs to check that assumption.

The [first contrast curve](docs/INTRINSIC-RECOVERY.md#contrast-against-science-and-blank-counts) shows why we need to budget time for background measurements. In one idealized comparison, 102,400 detections and 30,000 background detections per region were enough to support a contrast change of 0.25. With only 3,000 background detections per region, even four times as many science detections left the answer uncertain under the same test. An [illustrative time budget](docs/SCIENCE-BLANK-TIME.md) includes four exposures. Predicting a real observation requires measured rates and overhead.

A [two-channel limit](docs/TWO-BIN-SHIFT-LIMIT.md#results) shows when to stop increasing exposure. If each source spectrum can shift independently by up to 0.09 standard deviations relative to its centred background, identical mixtures can look exactly like mixtures whose contrasts differ by 0.25. We need an independent wavelength reference or more spectral information to distinguish those cases.

In the [hardware comparison](docs/REGISTRATION-CHOICE.md#sensitivity-to-the-analysis-and-the-channel-edges), two channels with a calibration exposure and four channels without one finish nearly tied under ideal transfer and equal rates. [Read noise](docs/REGISTRATION-READOUT.md#results) can reverse their order. Measure actual overhead, noise and throughput before selecting a camera.

## What could change our direction?

| If we see this | What we do next |
|---|---|
| Identical mixtures appear different when the wavelength scale moves | Measure a reference line alongside the sources and [allow for the remaining shift](docs/SHIFT-ROBUSTNESS.md) when testing a new session. |
| Background light has a different spectrum in each path | [Measure both backgrounds](docs/SOURCE-CONTRAST-BOUNDS.md#when-both-apertures-see-the-same-background) with the sources off. Include the remaining uncertainty when deciding whether the regions differ. |
| We collect slightly fewer photons than planned | [Choose a precomputed count budget from the totals](docs/SCIENCE-BLANK-TIME.md#protecting-the-comparison-against-rate-errors) before inspecting the wavelengths. Check whether the loss changed the spectrum. |
| Faint signals get harder to recover as we read more channels | Compare grouping light before electronic readout with combining samples afterward. |
| Two regions change rank when we change the weights | Show both comparisons. Total light gives brighter regions more influence. An average across regions gives each region an equal vote. |
| Swapping the order of emitters leaves the spectrum identical | Report distance ordering as unknown and look for an independent distance measurement. |
| A match disappears once we include uncertainty | Report which missing measurement could distinguish the candidates, or leave them tied. |

## How to judge the measurement after software replication

The proposed screening target is to **detect at least 80 in 100 real differences** of the specified size and **raise at most 5 false alarms in 100 comparisons of equal mixtures**. These are rates we want to support with independent trials and confidence bounds. The first bench pilot estimates the noise and drift needed to plan that validation.

The next report should show a detection curve, a false-alarm curve and one example where the system correctly says **unknown**. A failed test should identify which assumption broke and what measurement could resolve it. [Detailed acceptance criteria](docs/NEXT-RESEARCH.md)

## Reading the results

A **fingerprint** is a short list of comparable properties, such as the mix of stars, dust and gas, with uncertainty attached to each. A missing measurement stays unknown. We see each region at the time its light was emitted. Comparing regions at a common date adds assumptions about their evolution. [Fingerprint definition](docs/FINGERPRINTS.md) · [Time model](docs/TEMPORAL-RECONSTRUCTION.md)

Use the [findings register](FINDINGS.md) for individual results, the [research programme](docs/RESEARCH-PROGRAMME.md) for study design and the [concept graph](docs/GRAPH-PLAN.md) for longer-term options. Update the status and evidence link here whenever a milestone changes.
