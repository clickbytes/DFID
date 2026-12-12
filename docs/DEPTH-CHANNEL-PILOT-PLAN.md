# Follow-up pilot plan · Mixed depth channels

Use this draft to decide whether to extend the console simulator with a mixed-depth study. The [analytical design check](DEPTH-CHANNEL-DESIGN.md) gives the expected gain of every contrast direction and the budget needed for one prespecified test. The pilot would test voxel recovery and contrast uncertainty when measurements share unknown or imperfectly calibrated depth support. Start with known mixing and independent Gaussian readout. Evaluate unknown calibration in a later protocol.

See the [instrument information study](INSTRUMENT-INFORMATION.md) for photon budgets, spectral controls and a proposed calibration bench.

## Proposed experiment

1. Build a 64³ emission-time truth grid for each test case. Vary transverse detail independently from depth contrast. Select factors and seed ranges before generating evaluation fields. Keep all C-series scenes and seeds available for regression.
2. Form the one-column and four-slab noiseless means. Apply the declared mixing operator to the four-slab means before applying noise. Use one predeclared field budget per comparison arm and charge for each reading. Record the assumed mixing parameter and noise covariance with the observation.
3. Give inference only the readings, geometry, mixing and noise model. Compute the common mean and the prespecified first-minus-last contrast. Report pointwise confidence intervals for the observable contrasts. For full mixing report unsupported depth contrasts.
4. Score on the original fine grid. Record voxel RMSE for the current one-column method, the four-slab method with zero mixing assumed, and an explicitly derived method using known mixing. Freeze how a bounded voxel estimate is formed before evaluation. Score contrast interval coverage and width separately from voxel RMSE.
5. Publish separate rows for all cases, geometry, budget, calibration parameters, pointwise support and outcomes. Compare the designs by seed clusters. The scene generator may share a seed across design arms. A noise stream may share draws across mixing settings at fixed detector geometry.

## Candidate factor grid and scoring rule

Use a separable synthetic field with independently varied transverse frequency and depth contrast. At fine-grid centres x and y in [−0.5, 0.5], set the cell value to 0.5 + 0.15 cos(2πf(x + y) + phase) plus the slab offset. Set offsets in near-to-far order to [c/2, 0, 0, −c/2]. The field stays within [0.10, 0.90] for the factors below. Draw phase uniformly in [0, 2π) once per seed from a scene stream independent of readout noise.

| Factor | Proposed values |
|---|---|
| Transverse frequency f | 2 and 11 cycles across the cube edge |
| First-minus-last contrast c | 0, 0.25 and 0.5 |
| Detector side | 16, 32 and 64 |
| Field budget | 1024 and 8192 |
| Fraction of channel mean mixed into average | 0, 0.5, 0.9 and 1 |
| Development seeds | 140000–140007 |
| Evaluation seeds | 141000–141063 |
| Unit-exposure reference SD | 0.02 |

Use the reference setup cost 0.05 and read variance fraction 0.25. For the one-column arm use the current uniform-prior estimator. For the naive four-channel arm use the same estimator per channel at its own reading SD while assuming zero mixing. For the aware four-channel arm, average the readings and divide each centred residual by 1 − a before adding the average back. Clamp each resulting point estimate to [0, 1] for voxel scoring. At a = 1, use the common mean clipped to the support for the point prediction and mark contrast intervals unsupported. Apply the same inverse-and-clip rule at a = 0, where it reduces to clipping each reading. Retain the uniform-prior estimate as a separate comparator. To verify exact C7 replay at a = 0, use the existing scenes and seeds with the uniform-prior arm. This separates the operator identity check from differences between estimators.

For contrast coverage, use the unbounded difference of the first and last readings divided by 1 − a. Its known standard error is sqrt(2)s/(1 − a). Intersect the symmetric Gaussian interval with [−1, 1]. Count empty intervals as misses. As the primary coverage sampling unit, use only the fixed first detector pixel per seed and condition. Report first-pixel coverage and its binomial interval across independent seeds. Report full-field coverage separately as a descriptive diagnostic. Use the independent analytic variance and noiseless controls for mechanical acceptance. A separate larger-seed confirmatory study would be needed for narrow per-cell empirical tolerances.

There are 9,216 evaluation rows at the four-channel condition level, each with all three paired voxel scores. Archive one-column estimates or score digests only once per scene, seed, detector and budget. For each family, size, budget and mixing report the paired mean RMSE gain and seed counts. Require all 64 gains above 1e-12 to call a gain consistent. Keep all losses and unresolved cases. The scope of this draft is a reproducible toy model.

## Controls to freeze

| Control | Expected observable behavior |
|---|---|
| Zero mixing | Existing four-slab readings and the uniform-prior C7 estimates replay under the same seed and budget. The aware estimate equals the clipped observations. |
| Full mixing | Opposite C2 depth arrangements with the same column have identical noiseless responses. Equal noise draws preserve that equality. |
| Constant depth | The four mean responses coincide before noise. Detector sampling and cost can still change error. |
| Noiseless nonzero contrast | Observable contrast attenuates by exactly 1 − a within numeric tolerance. |
| Unequal resource settings | The audit rejects a four-channel design if setup leaves no positive exposure. |
| Data boundary | Changing withheld truth while holding observations fixed leaves the estimate unchanged. |
| Known independent noise | For a fixed contrast, the interval coverage follows the Gaussian prediction within a predeclared tolerance. |

## Ownership and reuse

| Responsibility | Existing component | Responsibility of a new implementation |
|---|---|---|
| Exact field and block averages | [VolumeGenerator](../sim/src/Simulation/VolumeGenerator.cs) and [ResolutionCases](../sim/src/Simulation/ResolutionCases.cs) | Generate only the separately specified test families and apply mixing before noise. |
| Exposure and Gaussian variance | [ObservationBudget](../sim/src/Application/ObservationBudget.cs) | Pass the same field-budget convention as C7. |
| Contrast uncertainty | [OverlapContrast](../sim/src/Application/OverlapContrast.cs) and [MeasurementInterval](../sim/src/Application/MeasurementInterval.cs) | Derive the new contrast support and intervals for the declared operator. Reuse shared interval primitives where their domains agree. |
| Scoring | [ResolutionStudy](../sim/src/Application/ResolutionStudy.cs) | Compare on the same fine grid and preserve raw error and paired counts. |
| CLI and archives | [ExperimentCommands](../sim/src/Cli/ExperimentCommands.cs) and [RunDirectory](../sim/src/Cli/RunDirectory.cs) | Wire a repeatable command and write data, provenance, decisions and hashes to a fresh directory. |

Keep detector response separate from the generation of latent truth and from inference. Readout calibration belongs in the observation contract. The five .NET projects already support these boundaries. This draft leaves protocol parameters and the decision to implement for the next research decision. The [physical programme gates](GRAPH-PLAN.md) remain open.
