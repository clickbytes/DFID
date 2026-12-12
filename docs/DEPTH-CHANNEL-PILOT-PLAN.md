# Follow-up pilot plan · Mixed depth channels

Use this draft to decide whether to extend the console simulator with a mixed-depth study. The [analytical design check](DEPTH-CHANNEL-DESIGN.md) gives the expected gain of every contrast direction and the budget needed for one prespecified test. The pilot would test voxel recovery and contrast uncertainty when measurements share unknown or imperfectly calibrated depth support. Start with known mixing and independent Gaussian readout. Evaluate unknown calibration in a later protocol.

## Proposed experiment

1. Build a 64³ emission-time truth grid for each test case. Vary transverse detail independently from depth contrast. Select factors and seed ranges before generating evaluation fields. Keep all C-series scenes and seeds available for regression.
2. Form the one-column and four-slab noiseless means. Apply the declared mixing operator to the four-slab means before applying noise. Use one predeclared field budget per comparison arm and charge for each reading. Record the assumed mixing parameter and noise covariance with the observation.
3. Give inference only the readings, geometry, mixing and noise model. Compute the common mean and the prespecified first-minus-last contrast. Report pointwise confidence intervals for the observable contrasts. For full mixing report unsupported depth contrasts.
4. Score on the original fine grid. Record voxel RMSE for the current one-column method, the four-slab method with zero mixing assumed, and an explicitly derived method using known mixing. Freeze how a bounded voxel estimate is formed before evaluation. Score contrast interval coverage and width separately from voxel RMSE.
5. Publish separate rows for all cases, geometry, budget, calibration parameters, pointwise support and outcomes. Compare the designs by seed clusters. The scene generator may share a seed across design arms. A noise stream may share draws across mixing settings at fixed detector geometry.

## Controls to freeze

| Control | Expected observable behavior |
|---|---|
| Zero mixing | Existing four-slab readings and C7 estimates replay under the same seed and budget. |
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
