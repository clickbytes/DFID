# Volume study v1 — preregistration

**Question.** How much depth structure can a fixed estimator recover when given four disjoint depth averages instead of one full-column average? The added averages are idealized synthetic evidence. They require four readings per sightline. We compare equal per-reading standard deviation, not an equal total photon budget. This is a controlled sensitivity study, not validation of an instrument or a forecast.

## Frozen design

- Unit cube of side 1 ly, centre 1000 ly away, reception year zero. Parallel rays and static flat geometry. Each layer samples its own retarded epoch. The moving fixture prescribes transverse translation. Values are dimensionless and bounded in [0,1].
- Cross six scenes (uniform, gaussian-cloud, filaments, overlapping-clouds, moving-cloud, multi-component), grids 16³, 32³, 64³, 128³ and additive Gaussian standard deviations 0, 0.01, 0.05, 0.10, 0.25. No missing pixels in the matrix. Missing-data tests are separate.
- Use ten matched scene seeds 42000–42009 across grid sizes and noise settings. Each seed is one cluster spanning all scenes. Generate both measurement geometries for every scene. The image contains no scene ID, seed, time, known depth or source field. Supply only grid shape, slab count, noise and the measured array to the estimator. Validate blind file replay separately.
- Every scene/size/noise/seed combination has three virtual resource profiles (cpu-reference, gpu-model, local-model). Replay the same logical projection under each. This yields 1200 pairs and 3600 profile rows. Do not count profiles or voxels as independent science samples.
- Run a separate cost pilot at seed 42 before the full matrix. Reserve the matrix until the blind controls pass. Keep every failure visible and restart only in a fresh directory. This is an exploratory benchmark with no fitted parameters.

## Metrics and decision

For each supported sightline, extend the estimated mean as a constant through its slab. Report voxel RMSE and MAE of this explicit representative, fraction of cells supported by a reading, slab-mean RMSE and empirical coverage of the central 95% slab intervals. Missing measurements retain null estimates and are excluded from conditional errors. The intervals refer only to slab means. Noisy near-zero data and a uniform prior can induce bias. Always report interval coverage. Do not infer uncertainty for individual voxels from those bounds.

The primary contrast is one-slab voxel RMSE minus four-slab voxel RMSE with complete noiseless data. Average over sizes and the five structured scenes within each seed. Require all ten paired seed gains above zero. Require a noiseless uniform-field RMSE below 1e-12 for both geometries and projection consistency below 1e-12. Report all noise levels even if adding depth measurements hurts performance. For sensitivity, bootstrap the ten complete seed clusters 2000 times with seed 81937 and report the interpolated 2.5% and 97.5% gain percentiles. Do not claim population generality.

Check the exact rank of each sampled projection per sightline. K disjoint mean rows have rank K and nullity N−K. Construct front-packed and back-packed alternatives with equal sums. Even noiseless data can fail to identify individual voxel values. Compare coverage with nominal 95% without assuming a calibrated posterior. Preserve UNKNOWN for entirely missing observations.

Machine comparisons use logical float64 input and output bytes. Charge one addition per voxel and one division per output as a simple operation count. The projection trace excludes scene synthesis, input validation, noise generation, inference, JSON and host transfers outside the declared profile. Separate actual elapsed time and managed allocation from virtual nanoseconds. Compare access orders in an independent memory benchmark. A modeled speed difference never qualifies a device. No GPU execution, quantum experiment or archive transfer is part of this protocol.
