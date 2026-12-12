# C7 · The sampled cost and error frontier

The 16² detector with four depth averages had the lowest mean voxel RMSE at every sampled budget for the five structured scenes. It also improved on the same-budget one-column reference in all 16 paired seed clusters at each budget. For the uniform control, 16² with one column gave the smallest error at each budget.

The [frozen protocol](COST-FRONTIER-PROTOCOL.md) varied total observation budget across the field while fixing unit-exposure SD at 0.02 and retaining the C3 cost model. All four frontier points use the same design. The comparison uses the same cases for selection and scoring.

| Budget | Structured RMSE | Gain over one column | Extra budget from previous point | Incremental gain per budget unit |
|---:|---:|---:|---:|---:|
| 1024 | 0.03956177 | 0.01631173 | — | — |
| 2048 | 0.03641036 | 0.01906750 | 1024 | 3.08 × 10⁻⁶ |
| 4096 | 0.03504281 | 0.02024852 | 2048 | 6.68 × 10⁻⁷ |
| 8192 | 0.03441949 | 0.02078144 | 4096 | 1.52 × 10⁻⁷ |

The last budget increment bought about one twentieth of the reduction per unit achieved by the first increment. Costs are dimensionless. The frontier is conditional on the scene mix, sampled designs and noise model.

## All sampled designs

| Budget | Detector side | Slabs | Structured RMSE | Uniform RMSE | Frontier |
|---:|---:|---:|---:|---:|---|
| 1024 | 16 | 1 | 0.05587350 | 0.00926548 | No |
| 1024 | 16 | 4 | 0.03956177 | 0.02072563 | Yes |
| 1024 | 32 | 1 | 0.05836197 | 0.02053241 | No |
| 1024 | 32 | 4 | 0.06765498 | 0.06302717 | No |
| 1024 | 64 | 1 | 0.08040709 | 0.06330107 | No |
| 1024 | 64 | 4 | 0.42496336 | 0.14994429 | No |
| 2048 | 16 | 1 | 0.05547786 | 0.00640191 | No |
| 2048 | 16 | 4 | 0.03641036 | 0.01346827 | Yes |
| 2048 | 32 | 1 | 0.05627507 | 0.01334270 | No |
| 2048 | 32 | 4 | 0.04601207 | 0.03400649 | No |
| 2048 | 64 | 1 | 0.06366482 | 0.03416100 | No |
| 2048 | 64 | 4 | 0.14260675 | 0.13133260 | No |
| 4096 | 16 | 1 | 0.05529133 | 0.00447389 | No |
| 4096 | 16 | 4 | 0.03504281 | 0.00910658 | Yes |
| 4096 | 32 | 1 | 0.05540008 | 0.00902168 | No |
| 4096 | 32 | 4 | 0.03817894 | 0.02061804 | No |
| 4096 | 64 | 1 | 0.05822289 | 0.02071171 | No |
| 4096 | 64 | 4 | 0.06753103 | 0.06315458 | No |
| 8192 | 16 | 1 | 0.05520092 | 0.00314479 | No |
| 8192 | 16 | 4 | 0.03441949 | 0.00629212 | Yes |
| 8192 | 32 | 1 | 0.05500723 | 0.00623346 | No |
| 8192 | 32 | 4 | 0.03497194 | 0.01339835 | No |
| 8192 | 64 | 1 | 0.05614615 | 0.01345922 | No |
| 8192 | 64 | 4 | 0.04575824 | 0.03408096 | No |

From a built checkout, run the following commands with a fresh output directory. The [archive](../sim/evidence/cost-frontier-v1) preserves all 2,304 score rows.

```sh
./sim/dfid experiment cost-frontier --output sim/runs/cost
(cd sim/runs/cost && sha256sum --quiet -c SHA256SUMS)
python3 -B sim/tests/cost_frontier.py
python3 -B sim/tests/cost_frontier.py --table
```
