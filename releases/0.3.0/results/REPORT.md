# Plane execution check

Side 256, common seed 42. Execution checks passed = True. The oracle broadcasts noiseless means. Its RMSE bounds only the piecewise constant representation.

| Scene | K | Oracle RMSE | Uniform RMSE | Sparse RMSE | Confidence coverage |
|---|---:|---:|---:|---:|---:|
| uniform | 1 | 0.000000 | 0.051632 | 0.051632 | 95.07 % |
| uniform | 4 | 0.000000 | 0.140535 | 0.140535 | 95.10 % |
| gaussian-cloud | 1 | 0.049961 | 0.070756 | 0.057537 | 95.07 % |
| gaussian-cloud | 4 | 0.025492 | 0.157744 | 0.052979 | 95.10 % |
| filaments | 1 | 0.061317 | 0.077738 | 0.068193 | 95.07 % |
| filaments | 4 | 0.042365 | 0.159621 | 0.067690 | 95.10 % |
| overlapping-clouds | 1 | 0.034428 | 0.060562 | 0.046498 | 95.07 % |
| overlapping-clouds | 4 | 0.018706 | 0.155072 | 0.054743 | 95.10 % |
| moving-cloud | 1 | 0.075437 | 0.089978 | 0.083502 | 95.07 % |
| moving-cloud | 4 | 0.042630 | 0.158942 | 0.082229 | 95.10 % |
| multi-component | 1 | 0.048643 | 0.065309 | 0.078777 | 95.07 % |
| multi-component | 4 | 0.026211 | 0.133140 | 0.106302 | 95.10 % |

Maximum managed allocation for noiseless projection was 5244256 bytes. One dense input would occupy 134217728 bytes. See performance.json for the separate process peak.

Confidence sets target slab means under known Gaussian noise. This single synthetic realization gives no generalization test.

## Measurement cost

At budget 1 per ray, one reading has SD 0.0516353. Each of four readings has SD 0.158114. Their average has SD 0.0790569.
Matching the precision of the single reading would require budget 1.58182 for four. Costs are dimensionless.

## Virtual placement

| K | Bank bytes | Fitting width | Selected tiles | Fallback tiles | Link bytes saved | Reduction (virtual ns) |
|---:|---:|---:|---:|---:|---:|---:|
| 1 | 65536 | 28 | 2560 | 0 | 134686720 | 8860913 |
| 4 | 65536 | 27 | 2560 | 0 | 136251392 | 9145329 |

Width zero means no column fits. Negative savings mean extra cost relative to whole-row adaptive placement. Host performance.json ends before virtual replay. No hardware ranking is supported.
