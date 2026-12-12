# Synthetic depth study

Primary contrast passed = True. Uniform control = True. Projection control = True. All seed gains positive = True.

The table gives equal-weight means of per-scene voxel RMSE for the five structured scenes. Confidence intervals resample complete seed clusters. The four-layer input supplies four measurements instead of one.

| Noise SD | Column RMSE | Four-slab RMSE | Gain | 95% interval | Column coverage | Four-slab coverage |
|---:|---:|---:|---:|---:|---:|---:|
| 0.00 | 0.055616 | 0.032679 | 0.022937 | [0.021828, 0.023976] | 100.00 % | 100.00 % |
| 0.01 | 0.056516 | 0.034158 | 0.022359 | [0.021267, 0.023386] | 63.70 % | 55.26 % |
| 0.05 | 0.073075 | 0.057429 | 0.015646 | [0.014667, 0.016621] | 55.08 % | 46.67 % |
| 0.10 | 0.108401 | 0.099040 | 0.009361 | [0.008267, 0.010486] | 50.77 % | 42.74 % |
| 0.25 | 0.239983 | 0.235602 | 0.004381 | [0.002429, 0.006210] | 44.38 % | 37.26 % |

Positive gain means lower error from the additional depth readings. Compare noisy mean coverage with 95%. Zero noise gives point intervals. Noiseless improvement follows from nested least squares and does not identify individual depths. Constant filling is a representative of many possible volumes.

1200 pairs use ten independent seed clusters. The 3600 profile rows reuse the same data. The resource model is uncalibrated. No hardware ranking or astronomical transfer is supported.
