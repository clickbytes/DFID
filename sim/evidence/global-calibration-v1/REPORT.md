# B6 synthetic calibration diagnostic

Joint coverage screen passed = True.
The target is the volume mean. The direct estimator and confidence limits are unbounded. Both methods know the marginal noise. Only the aware method preserves the shared variance.

| Slabs | Offset | Hits assuming independence | Expected | Hits accounting for covariance | Expected |
|---:|---|---:|---:|---:|---:|
| 1 | None | 585/600 (97.50 %) | 95.00 % | 585/600 (97.50 %) | 95.00 % |
| 1 | Shared | 441/600 (73.50 %) | 70.35 % | 572/600 (95.33 %) | 95.00 % |
| 4 | None | 568/600 (94.67 %) | 95.00 % | 568/600 (94.67 %) | 95.00 % |
| 4 | Shared | 424/600 (70.67 %) | 70.17 % | 570/600 (95.00 %) | 95.00 % |

- K = 1 paired coverage gain 0.2183 [0.1867, 0.2517] at 95%. Screen passed = True.
- K = 4 paired coverage gain 0.2433 [0.2100, 0.2783] at 95%. Screen passed = True.

## Exploratory mean errors

Each entry gives bias and RMSE. The two posterior estimators ignore cross-reading correlation.

| Slabs | Offset | Direct | Uniform prior | Sparse prior |
|---:|---|---:|---:|---:|
| 1 | None | -0.000028, 0.002903 | 0.026131, 0.030311 | -0.010453, 0.014247 |
| 1 | Shared | -0.000090, 0.005672 | 0.026270, 0.030591 | -0.010445, 0.014530 |
| 4 | None | -0.000120, 0.003131 | 0.061622, 0.068909 | -0.015209, 0.024202 |
| 4 | Shared | -0.000182, 0.005983 | 0.061681, 0.069042 | -0.015171, 0.024202 |

Intervals concern repeated synthetic exposures. No individual depth, astronomical mass, hardware or physical instrument is validated.
