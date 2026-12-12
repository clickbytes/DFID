# DFID.Sim 0.4.0 preview 2 · Information recovery

Choose detector geometry jointly with exposure and expected scene structure. The tested costs are dimensionless. The pilots establish conditional behavior in the simulator. The physical feasibility gates remain open.

| Pilot | Observation | How to reproduce |
|---|---|---|
| C1 | Refining the output preserved error when the readings stayed fixed. | [Resolution report](SPRINT-V04.md) |
| C2 | Four depth means reduced the set of compatible binary profiles. At 64 depth cells with half occupancy, roughly 2.74 × 10¹⁶ profiles remained per ray. | [Ambiguity report](SPRINT-V04.md#c2--a-constructive-depth-ambiguity) |
| C3 | At fixed field budget, 64² gave more error than 16² at every sampled positive noise level in the paired comparison. | [Noise report](NOISE-RESULTS.md) |
| C4 | Shared calibration narrowed a difference interval when included in the covariance. | [Overlap report](OVERLAP-RESULTS.md) |
| C5 | Under known independent Gaussian noise, the pointwise measurement set passed all 30 supported cells. Both posteriors undercovered at low densities. | [Coverage report](STRATIFIED-COVERAGE-RESULTS.md) |
| C6 | Evolution variance dominated the synthetic tracer interval by 1,000 years. Omitting it reduced coverage to 17.04%. | [Epoch report](EPOCH-UNCERTAINTY-RESULTS.md) |
| C7 | For the original structured scene mix, 16² with four depth averages led at all four sampled field budgets. | [Cost frontier](COST-FRONTIER-RESULTS.md) |
| C8 | The C7 choice passed in four of six family and budget cells. Transverse bands favoured 64² with one column. | [Transfer report](SCENE-TRANSFER-RESULTS.md) |

Use the [console instructions](../sim/README.md) to build the simulator. Run the study commands with new output directories, then use the corresponding audit from each report. The repository verifiers repeat every C-series pilot. The outputs retain the original protocol and build revisions.

See the [depth channel mixing design](DEPTH-CHANNEL-DESIGN.md) for a quantitative follow-up under the existing synthetic budget model.

The next decision is whether an instrument can obtain the kinds of independent depth measurements assumed here. A follow-up should declare a synthetic measurement operator, vary transverse and depth structure and test held-out scenes at specified budgets. Timeline uncertainty and calibration should remain explicit in any later comparison of environmental fingerprints.
