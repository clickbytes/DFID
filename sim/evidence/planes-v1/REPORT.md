# Plane execution check

Side 256, common seed 66000. Execution checks passed = True. The oracle broadcasts noiseless means. Its RMSE bounds only the piecewise constant representation.

| Scene | K | Oracle RMSE | Uniform RMSE | Sparse RMSE | Confidence coverage |
|---|---:|---:|---:|---:|---:|
| uniform | 1 | 0.000000 | 0.049954 | 0.049954 | 95.01 % |
| uniform | 4 | 0.000000 | 0.098145 | 0.098145 | 94.95 % |
| gaussian-cloud | 1 | 0.046617 | 0.067073 | 0.054827 | 95.01 % |
| gaussian-cloud | 4 | 0.030571 | 0.102955 | 0.051058 | 94.95 % |
| filaments | 1 | 0.061388 | 0.076808 | 0.068173 | 95.01 % |
| filaments | 4 | 0.042410 | 0.106252 | 0.064363 | 94.95 % |
| overlapping-clouds | 1 | 0.032619 | 0.058156 | 0.044543 | 95.01 % |
| overlapping-clouds | 4 | 0.024945 | 0.100139 | 0.050644 | 94.95 % |
| moving-cloud | 1 | 0.079802 | 0.092753 | 0.087135 | 95.01 % |
| moving-cloud | 4 | 0.042053 | 0.105341 | 0.065872 | 94.95 % |
| multi-component | 1 | 0.049146 | 0.064908 | 0.077759 | 95.01 % |
| multi-component | 4 | 0.025249 | 0.084540 | 0.092263 | 94.95 % |

Maximum managed allocation for noiseless projection was 5244272 bytes. One dense input would occupy 134217728 bytes. See performance.json for the separate process peak.

Confidence sets target slab means under known Gaussian noise. This single synthetic realization gives no generalization test.
