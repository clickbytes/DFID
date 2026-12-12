# DFID findings

Use the stable ID and the linked source together when compiling a report. Preserve the evidence type, assumptions and limits with each claim. The initial register covers the main A–C study decisions, the spectral studies and selected controls through [ad2e9c8](https://github.com/clickbytes/DFID/tree/ad2e9c8). The linked reports contain the full parameter grids and reproduction procedures.

## Highlights

- **F072 · Which exposure matters most?** At unequal source fractions of 75% and 25%, replacing one science exposure with a [background measurement](docs/FEEDBACK-PILOT.md#f072--isolating-the-value-of-the-extra-blank) gained about 12 percentage points. Updating the last choice in [F071](docs/FEEDBACK-PILOT.md#f071--what-the-final-observation-changed) gained about 0.3 points against a different control.
- **F078 · Exposure time buys limited protection against drift.** The [105-minute comparison](docs/ADAPTIVE-TRANSFER.md#f078--how-far-the-repeat-held-up) passed the tested shifts through ±0.01 line SD but missed at ±0.02.
- **F054 · More photons can leave a source change unknowable.** In the [two-channel example](docs/TWO-BIN-SHIFT-LIMIT.md), independent shifts can reproduce both count distributions of a genuinely different pair.
- **F053 · A sampler can pass its checks while the measurement misses its target.** All four [development cells](docs/COUNT-DEVELOPMENT.md) matched predictions while power and drift tolerance fell short.
- **F010 · Calibration can dominate photon count.** Under the same differential wavelength error, quadrupling detections raised false alarms from 16% to 39%.
- **F013 · The preferred physical readout changes with flux.** Four channels led at low counts and 32 at high counts in one read-noise scenario.
- **F016 · A balanced control can miss a background error.** Include a pair with equal nonzero source contrast and unequal backgrounds.
- **F009 · Distance needs independent evidence.** Two different emitter orders can produce identical spectra.

## Reconstruction and comparison

| ID | Evidence | Finding and scope | Source |
|---|---|---|---|
| F001 | Simulation | Four ideal depth averages improved reconstruction at equal noise per reading. Equalizing total precision reversed the improvement. | [A series](docs/SPRINT-V02.md) |
| F002 | Simulation | A sparse prior often reduced voxel error while giving unreliable uncertainty estimates. Keep the uniform baseline for comparison. | [B series](docs/SPRINT-V03.md) |
| F003 | Synthetic control | Finer output grids preserved error at fixed data. Four depth means still admitted about 2.74 × 10¹⁶ binary profiles per ray at 64 cells and half occupancy. | [C1–C2](docs/SPRINT-V04.md) |
| F004 | Simulation | At fixed field budget 64² had higher error than 16² across tested positive noise levels. The C7 choice of 16² and four averages transferred in four of six C8 cases. Transverse bands favoured 64² and one column. | [C3 and C7–C8](docs/V04-RESULTS.md) |
| F005 | Simulation | Shared calibration narrowed a difference interval. Under known independent Gaussian noise, measurement sets passed all 30 supported cells while both posterior methods undercovered near zero. | [C4–C5](docs/V04-RESULTS.md) |
| F006 | Simulation | Omitting evolution variance reduced synthetic tracer coverage to 17.04% at the 1000-year horizon. | [C6](docs/EPOCH-UNCERTAINTY-RESULTS.md) |
| F007 | Synthetic control | Cross-covariance assumptions changed the OBS fingerprint ranking. Singular covariance made the overall result unknown. | [Fingerprint controls](docs/FINGERPRINT-EVIDENCE-PLAN.md) |
| F008 | Archive audit | The M31 candidate failed eligibility review. Permission, calibration and tracer lineage remain unresolved. Real-data transfer remains open. | [S07](docs/ARCHIVE.md) |
| F009 | Identifiability | Swapping optically thin emitters at fixed apparent fluxes and line profiles preserves the spectrum. In the ideal four-layer model full mixing also removes all three depth contrasts. | [Projection](docs/INSTRUMENT-INFORMATION.md#what-would-supply-depth-evidence) and [mixing](docs/DEPTH-CHANNEL-DESIGN.md) |

## Spectral instrument

These forecasts compare projected emission components. D denotes line separation in observed line standard deviations. The paired screening target is 80% detection power at a one-sided false-alarm rate of at most 5%. The held-out bench measurements remain pending.

| ID | Evidence | Finding and scope | Source |
|---|---|---|---|
| F010 | Exact count model | At D = 2 and target-only shift +0.1 line SD, false alarms rose from 4.65% to 15.98% at 1600 detections per aperture and reached 38.82% at 6400. Shared shifts largely cancelled under the matched null. | [Drift](docs/SPECTRAL-PAIR-FORECAST.md#model-and-test) |
| F011 | Exact count model | With 6400 detections per region and contrast 0.25, the tolerable target shift was 0.0054 line SD at D = 1 and 0.0845 at D = 2 for an aligned reference. | [Calibration](docs/SPECTRAL-PAIR-FORECAST.md#calibration-target-for-80-power) |
| F012 | Local Fisher information | Two bins lose contrast identifiability with a freely fitted shift. Continuous readout retained 1.94% of known-shift information at D = 1 and 31.51% at D = 2. Sixteen ideal channels retained over 93% of the fitted-shift information at D = 1, 2 and 4. | [Spectral shape](docs/SPECTRAL-READOUT-INFORMATION.md) |
| F013 | Noise model | At D = 2 and independent 3 e⁻ RMS reads, four physical channels retained 74% versus 61% for 32 channels at 400 expected electrons. At 6400 the Gaussian approximation gave 80% versus 94%. Digital grouping retains the original read noise. | [Readout](docs/SPECTRAL-READOUT-INFORMATION.md#when-more-channels-incur-more-read-noise) |
| F014 | Exposure model | At D = 2 and 1 source e⁻/s, increasing symmetric background from 1 to 2 e⁻/s moved the required exposure from 1160 to 1738 s, crossing the 1352 s reference. | [Background](docs/SPECTRAL-PAIR-FORECAST.md#background-can-reverse-the-preferred-design) |
| F015 | Approximation | With four independent blanks, 1% leakage, residual differential bias bounded at 0.0005 e⁻/s and 20 s overhead together raised elapsed time from 1297 to 1390 s. | [Joint budget](docs/SPECTRAL-PAIR-FORECAST.md#joint-operating-budget) |
| F016 | Exact count model | At equal intrinsic contrast 0.25 and D = 2, changing one source fraction from 0.5 to 0.6 raised false alarms from 4.9% to 24.5% at 6400 counts per region. A zero-contrast pair misses this effect. | [Dilution](docs/SPECTRAL-PAIR-FORECAST.md#background-dilution-can-mimic-a-contrast-difference) |
| F017 | Approximation | For 1200 s the optimal sequential blank share rose from 12.2% for dilution alone to 40.8% with spectral asymmetry correction. Predicted power fell from 88.1% to 60.2%. | [Time allocation](docs/SPECTRAL-PAIR-FORECAST.md#split-a-fixed-elapsed-budget-between-science-and-blank) |
| F018 | Design calculation | The 2% false-alarm and 90% power scenario required 312 independent trials per class. With 13 trials per session and assumed correlation 0.10 the model required 650 per class. | [Validation](docs/SPECTRAL-BENCH-PROTOCOL.md#sensitivity-to-shared-session-conditions) |
| F019 | Analytical control | For two regions with fluxes 9 and 1 and contrasts +0.2 and −0.6, integrated contrast is +0.12 while mean regional contrast is −0.20. The weighting changes the sign relative to zero. | [Aggregation](docs/NEXT-RESEARCH.md#1-define-the-quantity-being-compared) |
| F020 | Monte Carlo control | All four 10,000-pair spectral cells fell inside simultaneous 99% prediction bounds. Target-only drift gave 1638 false alarms versus 456 when aligned. | [Count check](docs/NEXT-RESEARCH.md#independent-count-check) |

## Archived controls and machine results

These entries backfill the earlier studies. The [concept revision](docs/REVISION-v0.2.md) describes the initial science scope. The [study reports](docs/RESEARCH-PROGRAMME.md) retain the original protocol and run context.

| ID | Evidence | Finding and scope | Source |
|---|---|---|---|
| F021 | Synthetic control | Across 200 seed clusters the image-only method abstained on every case. The ideal probe gained 0.12854 in Brier score at noise SD 0.5. Shuffling the probe reversed the gain. | [S03 and S04](sim/evidence/2026-12-12/REPORT.md#synthetic-depth-and-instrument-checks) |
| F022 | Virtual acquisition | With median CPU service assumptions the regular stream dropped zero frames, the burst dropped 12 and a storage fault dropped seven. Storage costs were illustrative. Platform ranking remains open. | [Stream replay](sim/evidence/2026-12-12/REPORT.md#virtual-acquisition) |
| F023 | Host measurement | Five of six integer layout models passed the timing threshold. The array-of-structures column model missed by up to 39.63% on held-out sizes, failing the overall screen. | [A1](docs/SPRINT-V02.md#machine-decision) |
| F024 | Virtual placement | At 128³ all 128 original tiles exceeded the 64 KiB bank limit. Splitting rows into 55, 55 and 18 columns eliminated capacity fallback at four layers and saved 17,296,384 modelled link bytes against full-row adaptive placement. | [A5](docs/SPRINT-V02.md#machine-decision) and [B2](docs/TILING.md) |
| F025 | Host measurement | On the tested CPU, budget-derived tiling slowed all eight primary cases by 1.03–34.97%. Plane traversal reduced paired medians by 10.81–41.16% in eight separate comparisons. | [B4](docs/HOST-TILING.md) and [B7](docs/HOST-LOCALITY.md) |
| F026 | Synthetic control | At 256³ the plane scorer matched the decomposition of voxel MSE to within 2.1 × 10⁻¹⁶ absolute on a single shared seed. | [B5](docs/SPRINT-V03.md#b5-and-b8--memory-and-information-loss) |
| F027 | Host measurement | The compact scorer reduced peak resident memory by 60.56–60.75% across five paired Linux runs. Scores and validation files matched byte for byte within every pair. | [B8](docs/PLANE-MEMORY.md) |
| F028 | Simulation | For the four-layer global mean with a shared offset, interval coverage was 424/600 under independence and 570/600 with covariance. This applies to the whole-volume mean. | [B6](docs/GLOBAL-CALIBRATION.md) |
| F029 | Simulation | With one reading at budget 1 as reference, the uniform four-layer estimator had a negative lower gain bound at budget 2.50 and a positive one at 3.00 on the sampled grid. | [B9](docs/SPRINT-V03.md#b9--which-budgets-improved-reconstruction) |

## Exposure planning

The [forecast guide](docs/SPECTRAL-FORECASTS.md) explains which results apply to each question and includes one replay command for F030–F050.

| ID | Evidence | Finding and scope | Source |
|---|---|---|---|
| F030 | Exact count model | At D = 1 and 10 events/s, power dropped from 80.012% to 79.900% as the integer threshold increased from 390 to 391. The first crossing was 1352 s. Every tested second from 1355 through 1500 passed. | [Exposure grid](docs/SPECTRAL-PAIR-FORECAST.md#does-extra-time-always-preserve-the-first-passing-result) |
| F031 | Timing sensitivity | With ±30 s variation and a shared integration window, knowing actual live time reduced the earliest feasible schedule by 71 s at D = 1 and 45 s at D = 2. This assumes fixed rates and count-independent timing. | [Duration study](docs/SPECTRAL-PAIR-FORECAST.md#value-of-measuring-actual-exposure-duration) |
| F032 | Timing sensitivity | Within ±30 s schedule variation and ±5 s timing error, the earliest feasible schedules were 1400 and 1205 s. A bounded clock error still saved 56 and 30 s respectively against one fixed threshold. | [Clock error](docs/SPECTRAL-PAIR-FORECAST.md#finite-precision-of-exposure-metadata) |
| F033 | Conditional count model | With equal Poisson aperture rates and ±30 s variation, a threshold indexed by total detections saved 68 s and 38 s compared with one fixed threshold. | [Count-conditioned test](docs/COUNT-CONDITIONED-EXPOSURE.md) |
| F034 | Rate sensitivity | With 60% of the combined rate in the target aperture, equal-rate thresholds gave 6.60% and 5.28% false alarms. At 40% even known rates left power below 64% at the same live durations. | [Unequal rates](docs/COUNT-CONDITIONED-EXPOSURE.md#when-the-two-apertures-have-unequal-rates) |
| F035 | Conditional count model | With the reference probability fixed at 0.5, conditioning on both totals held false alarms below 5% in six representative count pairs, while faint-target power stayed near 63%. | [Separate totals](docs/COUNT-CONDITIONED-EXPOSURE.md#condition-on-both-recorded-totals) |
| F036 | Two-sample model | At 6400 counts per aperture the Fisher test rejected equal observed fractions in 24.50% of unequal-background cases with identical source contrasts. Interpreting this as an intrinsic difference would misclassify the source. | [Unknown spectra](docs/COUNT-CONDITIONED-EXPOSURE.md#two-unknown-spectra) |
| F037 | Bounded source fractions | At 6400 counts per aperture and ±0.05 bounds, conservative intrinsic-contrast power fell from 84.30% at central source fractions to 36.45% at an allowed endpoint pair. | [Contrast bounds](docs/SOURCE-CONTRAST-BOUNDS.md) |
| F038 | Exact ambiguity | For source-share centres 0.60 and 0.50, bounds of ±0.09356 (rounded) admit an equal-contrast pair with the same two-bin likelihood as contrasts 0.50 and 0.25. Longer exposure cannot distinguish that pair. | [Dilution witness](docs/SOURCE-CONTRAST-BOUNDS.md#an-exact-ambiguity-from-background-dilution) |
| F039 | Spectral design | For the F038 pair a central-band test gave 87.71% power and 4.70% false alarms at 1600 target events. Increasing the assumed background width from 2 to an actual 2.1 raised false alarms to 16.83%. | [Central band](docs/SOURCE-CONTRAST-BOUNDS.md#breaking-the-ambiguity-with-a-central-wavelength-band) |
| F040 | Analytical control | With 1600 counts per aperture the F038 pair retained at least 95.57% power for a shared background width of 1.9–2.1. Allowing separate widths reduced worst power to 25.73% after adjusting the cutoff. | [Paired counts](docs/SOURCE-CONTRAST-BOUNDS.md#when-both-apertures-see-the-same-background) |
| F041 | Calibration budget | For the F038 pair a screen with 30,000 stable blank counts per path bounds false alarms at 4.98% across the stated range and power from below at 85.43% for matched backgrounds. | [Blank transfer](docs/BLANK-TRANSFER.md#results-for-stable-blanks) |
| F042 | Exact blank model | For the F038 pair the original screen suffices at 6400 blank events per path. Changing both cutoffs allows 500 with ≤4.874% false alarms and ≥81.50% matched power. One 400-event rule fails. | [Exact screen](docs/BLANK-TRANSFER.md#what-the-exact-blank-distribution-saves) |
| F043 | Composite null | With aligned symmetric templates, 102400 science and 30000 blank events per aperture suffice to certify ≥80% power at two specified alternatives and ≤5% false declarations across the model null. Lower tested budgets remain unresolved. | [Intrinsic recovery](docs/INTRINSIC-RECOVERY.md#a-sufficient-count-budget) |
| F044 | Count forecast | At 102400 science events per path the first certified contrast difference on a 0.01 grid fell from 0.42 to 0.19 when blanks increased from 3000 to 30000. This bound assumes stable calibration. | [Contrast curve](docs/INTRINSIC-RECOVERY.md#contrast-against-science-and-blank-counts) |
| F045 | Elapsed-time model | At illustrative science rates of 100 events/s, four sequential exposures in one hour certified a difference of 0.18 at 25–40% blank time on a five-point grid, versus 0.19 for equal time. | [Time split](docs/SCIENCE-BLANK-TIME.md#results) |
| F046 | Rate stress test | A 0.5% loss in all rates caps fixed-quota power at 58.06% in the one-hour example. Selecting once by totals retains ≥80.36% power at contrast difference 0.18 for unchanged spectral shapes. | [Rate protection](docs/SCIENCE-BLANK-TIME.md#protecting-the-comparison-against-rate-errors) |
| F047 | Shift control | At opposite source shifts of ±0.10 line SD the aligned one-hour rule falsely declares an increase with probability ≥80.36% for one equal pair. Enclosing shifts up to 0.01 SD still certifies a 0.25 increase under the alternative. | [Shift robustness](docs/SHIFT-ROBUSTNESS.md#a-false-discovery-and-its-control) |
| F048 | Four-bin score | At ±0.05 line SD, weighting the outer channels reduced the first certified difference from 0.20 to 0.10 with known shares and 0.56 to 0.49 with estimated shares under matched concentration bounds. At alignment it lost sensitivity. | [Channel weights](docs/FOUR-BIN-SCORE.md#finite-count-comparison) |
| F049 | Offline channel design | At h = 0.05 line SD, separate edges for shift scoring and share estimation lowered the nominal sufficient contrast difference from 0.49 to 0.35. This compares one score family without read noise. | [Separate edges](docs/FOUR-BIN-SCORE.md#results-for-separate-edges) |
| F050 | Finite spectral window | At ±4 line SD, retaining the original blank quota caps power at 3.28 × 10⁻⁷ (rounded). Updating quotas and probabilities gives a sufficient difference of 0.49 with six bins versus 0.61 with four. | [Detector window](docs/DETECTOR-WINDOW.md#results) |

## Sampling diagnostics

| ID | Evidence | Finding and scope | Source |
|---|---|---|---|
| F051 | .NET development check | With adjacent labels 60000 of 60000 triples satisfied a modular relation. Hashing only the seed left 571 matches in a seed-dependent check. A full key and counter yielded none on these draws. | [Stream audit](docs/COUNT-STREAM-AUDIT.md#results) |
| F052 | Binary diagnostic | Direct streams agreed on the same side 768 times in 10000 positions versus an independent prediction interval of 48–112. All designated pair summaries passed. | [Binary control](docs/STREAM-BIN-CONTROL.md#results) |
| F053 | Development replay | The eight development streams reproduced all four count intervals. Only 76.51% of true changes were detected. Target-only drift gave 15.49% false alarms. A strict cutoff missed 306 boundary cases. | [Development evidence](docs/COUNT-DEVELOPMENT.md) |
| F058 | Development uncertainty | Simultaneous 95% intervals from F053 cross 5% for both aligned and common-shift nulls. The target-only interval lies above 5% and the detection interval below 80% under independent trials. | [Interval check](docs/COUNT-DEVELOPMENT.md#what-the-rates-support) |
| F063 | Development replay | A standalone .NET audit reproduced all 80,000 F053 records and 40,000 paired decisions in both traversals. The main simulator and independent evaluation remain separate. | [Cross-runtime check](docs/COUNT-DEVELOPMENT.md#independent-net-replay) |

## Intrinsic comparison limits

| ID | Evidence | Finding and scope | Source |
|---|---|---|---|
| F054 | Exact two-bin ambiguity | At independent shift bounds of at least 0.0879266851 line SD, equal contrasts of 0.125 and unequal contrasts of 0.25 and 0 can have identical count laws with source shares of one half. | [Shift limit](docs/TWO-BIN-SHIFT-LIMIT.md#results) |
| F055 | Matched exposure budgets | At equal reference and science rates, a 0.01 line SD transfer allowance reversed the ordering of two conservative budgets for a calibrated two-bin test and a four-bin score. | [Calibration trade-off](docs/REGISTRATION-CHOICE.md#results) |
| F056 | Analysis sensitivity | At perfect transfer and equal rates a tighter four-bin bound cut the calibrated advantage from 5186 to 70 mean event intervals per path. A small edge change reversed the ordering. | [Response range](docs/REGISTRATION-CHOICE.md#sensitivity-to-the-analysis-and-the-channel-edges) |
| F057 | Read-noise forecast | At 16 reads and 3 electrons RMS, two physical channels cost 95 fewer event intervals than the weighted four-bin candidate. Grouping four channels after readout cost 176 more. Fixed-RMS correlation of 0.5 reversed the ordering. An independent count monitor is assumed. | [Readout control](docs/REGISTRATION-READOUT.md#results) |

## From spectra to a candidate ranking

| ID | Evidence | Finding and scope | Source |
|---|---|---|---|
| F059 | Exact ambiguity | In a one-feature comparison, swapping two candidates changes the true winner and preserves the entire left/right count law. A tie can produce that same law. | [Swapped candidates](docs/SPECTRAL-RANK-CONTROL.md#when-the-correct-winner-changes-but-the-data-do-not) |
| F060 | Analytical control | With known 50% source shares, four bands distinguished the F059 pair with 97.62% correct and 2.38% unknown at 102,400 detections per candidate. | [Outer bands](docs/SPECTRAL-RANK-CONTROL.md#results-with-equal-source-shares) |
| F061 | Calibration failure | At 75% and 25% source shares, the uncorrected rule chose a winner on 94.78% of ties. Swapping the pair moved success from <0.001% to >99.99%. With exact shares, reallocating 204,800 events raised the worse success rate from 66.77% to 79.00%. | [Unequal shares](docs/SPECTRAL-RANK-CONTROL.md#results-with-unequal-source-shares) |
| F062 | Adaptive scheduling bound | For the F059 pair and tie, reaching 80% correct on both orders with at most 5% winners on the tie requires a potentially distinguishing measurement in at least 77.5% of sessions. This assumes identical observation laws up to that measurement. | [Policy limit](docs/ADAPTIVE-OBSERVATION.md#a-limit-on-adaptive-schedules) |

## Adaptive observation

The [study summary](docs/ADAPTIVE-SUMMARY.md) connects F063–F078 to the protocols, counts, evidence and next experiment.

| ID | Evidence | Finding and scope | Source |
|---|---|---|---|
| F064 | Synthetic fixed schedules | Under measured blank subtraction, spending longer on the higher background changed worse-order success from 46.85% to 50.54% at unequal fractions and from 89.97% to 85.67% at equal fractions. | [One-hour test](docs/ADAPTIVE-RESULTS.md#f064--paying-for-the-background) |
| F065 | Symmetry failure | With opposite background offsets, assuming symmetry declared winners on 53.15% of true ties against 1.27% with measured blank subtraction in one unequal-share setting. | [Paired calibration](docs/ADAPTIVE-RESULTS.md#f065--the-cost-of-assuming-symmetry) |
| F066 | Schedule equivalence | On 110,592 selection sessions the learned split matched the rate rule. Reversing the order of the same extra exposures changed no final decision under stationary prefix coupling. | [Allocation check](docs/ADAPTIVE-RESULTS.md#f066--what-the-simpler-policies-learned) |
| F067 | Policy selection | Worst-cell success was 62.52% for Monte Carlo and 62.92% for a one-step policy. The latter was selected from 26 comparators. These are development results. | [Selection comparison](docs/ADAPTIVE-RESULTS.md#f067--does-the-second-decision-help) |
| F068 | Paired assessment | At unequal source fractions a rate-based pair of extra exposures improved worse-order success over equal time by 14.88–15.48 points across 12 settings. A one-step planner added 0.64–0.94 points. All 12 paired lower bounds were positive for both changes. | [One-hour gains](docs/ADAPTIVE-RESULTS.md#f068--the-value-of-repeating-a-blank) |
| F069 | Policy rejection | The two-step Monte Carlo policy trailed the one-step policy in 17 of 18 settings with simultaneous bounds. One setting was unresolved. None of the four primary policies cleared 80% correct on unequal fractions. | [Independent assessment](docs/ADAPTIVE-RESULTS.md#f069--should-we-use-monte-carlo-control) |
| F070 | Readout control | A guard returned unknown on 8,192 indistinguishable triples. Mislabelled counts produced the same 68 winner declarations on each of the three assignments. | [Readout identity](docs/ADAPTIVE-RESULTS.md#f070--readout-identity) |
| F071 | Matched feedback | Updating the final action improved worse-order success over committing it early in five of 21 settings with simultaneous bounds. There was no supported advantage over the matched one-step planner. | [Feedback test](docs/FEEDBACK-PILOT.md#f071--what-the-final-observation-changed) |
| F072 | Exposure control | At 75% and 25% source fractions, replacing one 624 s science slot with a blank improved worse-order success by 11.56–12.04 percentage points at fixed cost. | [Extra blank](docs/FEEDBACK-PILOT.md#f072--isolating-the-value-of-the-extra-blank) |
| F073 | Schedule ceiling | With 75% and 25% source fractions, the simultaneous upper bounds on any of 19 plans producing a correct result were below 76.86% for all tested distinct pairs under the frozen estimator. | [Schedule limit](docs/FEEDBACK-PILOT.md#f073--a-limit-for-all-19-schedules) |
| F074 | Duration grid | With exact transfer, 90 minutes was the first tested time when all four policies met the joint criteria at 75% and 25% source fractions. The grid step was five minutes. | [Time sweep](docs/ADAPTIVE-BUDGET.md#f074--the-first-supported-time-on-this-grid) |
| F075 | Usable count rates | In one simulated hour tripling the science rate passed for all four policies. Tripling only the blank rate left minimum correct below 80%. Rates and transfer were assumed known. | [Rate sweep](docs/ADAPTIVE-BUDGET.md#f075--which-counts-to-increase) |
| F076 | Transfer failure | At 90 minutes opposite residual shifts of 0.05 line SD in the science backgrounds reduced the minimum correct rates to 42.44–44.21% across directions and policies. | [Stress test](docs/ADAPTIVE-BUDGET.md#f076--what-if-the-background-changes) |
| F077 | Analytical limit | At a persistent residual of +0.05 line SD on A and −0.05 on B, the fixed rule's probability of falsely choosing A on the specified tie tends to one as exposure grows. Reversing the shifts favours B. | [Transfer bias](docs/ADAPTIVE-TRANSFER.md#f077--why-more-time-can-break-a-tie) |
| F078 | Transfer grid | On fresh draws RatePair at 90 minutes was inconclusive even at zero residual. At 105 minutes it passed the tested offsets through ±0.01 line SD but failed at ±0.02. | [Residual sweep](docs/ADAPTIVE-TRANSFER.md#f078--how-far-the-repeat-held-up) |

## Recording and reuse

Append a row for each new material result, including null results, failed controls and reversals. Allocate the next unused F number. Keep old IDs stable. For corrections, link the superseding entry from the original row. Include the evidence type, conditions, outcome, limitation and a relative link to the reproducible report or archived run. Cite the register revision when exporting a document. Keep experimental proposals in the [research programme](docs/RESEARCH-PROGRAMME.md) or [bench protocol](docs/SPECTRAL-BENCH-PROTOCOL.md) until results exist.
