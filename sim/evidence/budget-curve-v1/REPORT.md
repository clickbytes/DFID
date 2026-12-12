# B9 · Four-layer resource curve

Positive gains favor four layers over one column at unit budget for the same estimator. At B = 87/55 the ray-average precision matches the column. At B = 4 the per-reading precision matches.

The structured gain averages voxel RMSE reductions across five scenes and 40 seed clusters. Approximate one-sided 95% lower bounds share a bootstrap adjustment of 0.000765 across all 18 aggregate contrasts. Scene gains are descriptive.

## Uniform prior

The smallest sampled budget with a positive lower bound is 3.

| Budget | Gain | Lower bound | Qualifies | uniform | gaussian-cloud | filaments | overlapping-clouds | moving-cloud | multi-component |
|---:|---:|---:|---|---:|---:|---:|---:|---:|---:|
| 1 | -0.078967 | -0.079732 | no | -0.086903 | -0.075227 | -0.082652 | -0.095835 | -0.073633 | -0.067487 |
| 1.25 | -0.050352 | -0.051117 | no | -0.067949 | -0.04619 | -0.053871 | -0.0661 | -0.044666 | -0.040933 |
| 1.5 | -0.032843 | -0.033608 | no | -0.053173 | -0.028296 | -0.036299 | -0.04771 | -0.026823 | -0.025088 |
| 1.581818 | -0.028505 | -0.02927 | no | -0.049125 | -0.023844 | -0.03195 | -0.043119 | -0.022385 | -0.021226 |
| 2 | -0.01255 | -0.013315 | no | -0.032923 | -0.007402 | -0.015978 | -0.026073 | -0.006002 | -0.007295 |
| 2.5 | -0.001141 | -0.001906 | no | -0.02011 | 0.004421 | -0.004593 | -0.013674 | 0.005769 | 0.00237 |
| 3 | 0.006178 | 0.005413 | yes | -0.011365 | 0.012031 | 0.002681 | -0.005588 | 0.013338 | 0.008428 |
| 3.5 | 0.01128 | 0.010515 | yes | -0.005014 | 0.017341 | 0.007725 | 0.000128 | 0.018616 | 0.01259 |
| 4 | 0.015045 | 0.01428 | yes | -0.000173 | 0.02126 | 0.011425 | 0.004396 | 0.022507 | 0.015636 |

## Sparse mixture

The smallest sampled budget with a positive lower bound is 1.5.

| Budget | Gain | Lower bound | Qualifies | uniform | gaussian-cloud | filaments | overlapping-clouds | moving-cloud | multi-component |
|---:|---:|---:|---|---:|---:|---:|---:|---:|---:|
| 1 | -0.00615 | -0.006915 | no | -0.087895 | 0.002304 | 0.000153 | -0.008999 | 0.002737 | -0.026944 |
| 1.25 | -0.001821 | -0.002586 | no | -0.068217 | 0.00881 | 0.001205 | -0.007401 | 0.009481 | -0.021201 |
| 1.5 | 0.00201 | 0.001245 | yes | -0.053173 | 0.013759 | 0.002705 | -0.005201 | 0.014595 | -0.015807 |
| 1.581818 | 0.003142 | 0.002377 | yes | -0.049125 | 0.01509 | 0.003244 | -0.004452 | 0.015978 | -0.014149 |
| 2 | 0.008073 | 0.007308 | yes | -0.032923 | 0.020306 | 0.006193 | -0.000871 | 0.021324 | -0.006587 |
| 2.5 | 0.012546 | 0.011781 | yes | -0.02011 | 0.024321 | 0.009752 | 0.002693 | 0.025363 | 0.0006 |
| 3 | 0.015863 | 0.015098 | yes | -0.011365 | 0.026934 | 0.012786 | 0.005348 | 0.028051 | 0.006192 |
| 3.5 | 0.018353 | 0.017588 | yes | -0.005014 | 0.028743 | 0.015144 | 0.007304 | 0.029933 | 0.01064 |
| 4 | 0.020271 | 0.019506 | yes | -0.000173 | 0.030062 | 0.016907 | 0.00881 | 0.031294 | 0.014284 |

The grid gives no continuous crossing estimate. Costs are synthetic and sparse inference remains experimental.
