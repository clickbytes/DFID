# Follow-up on measurement uncertainty

All six synthetic scenes contribute to coverage. Empty confidence sets count as failures. The RMSE contrast uses the five structured scenes and resamples whole seeds.

| Condition | SD | Posterior coverage | Confidence coverage | Empty fraction | Screen |
|---|---:|---:|---:|---:|---|
| column | 0.05 | 61.08 % | 95.07 % | 1.20 % | True |
| four | 0.05 | 54.88 % | 95.12 % | 1.29 % | True |
| matched | 0.10 | 51.66 % | 95.12 % | 1.41 % | True |

## Paired voxel RMSE reduction relative to a single column

- four gives 0.014730 with 95% interval [0.013931, 0.015456].
- matched gives -0.027113 with 95% interval [-0.028055, -0.026250].

Matched precision doubles SD for each of four readings. Their average has the original column variance. The extra measurements are idealized. This is a separate sensitivity study. Confidence sets address scalar means under known Gaussian noise. They do not identify individual voxels.
