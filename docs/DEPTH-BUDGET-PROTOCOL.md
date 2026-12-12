# B1 and B3 · Frozen sparse inference and exposure study

This follow-up to the [precision reversal](SPRINT-V02.md) uses [new settings](../sim/protocols/depth-budget-v1.json). Freeze before generating any seed 62000 through 62031. Development may use 700 through 709. Earlier opened data motivated the model. The six scene families are unchanged. This tests additional random draws within those families only.

## Design

1. Generate each 32³ emission-time density once per scene and seed. Use all six scenes in the protocol, no masking, independent noise streams for K = 1 and K = 4. Within each K use identical standardized draws across conditions. Within each cell present exactly the same observations to the uniform and sparse estimators. Seed, scene, condition, truth and the other geometry are unavailable to each estimator. All inputs are dimensionless.
2. With per-ray budget B, per-reading setup h and fraction f of reference variance attributed to read noise, set t = (B − Kh)/K and variance = 0.05² × ((1−f)/t + f/t²). Compare matched exposure, setup cost, setup plus read noise and extra exposure. The last condition provides four times the budget for K = 4. This is a declared Gaussian cost proxy with no instrument calibration. Log the budget required for four readings to match the equivalent column SD of the corresponding single reading.
3. Fit the low-component weight of a mixture of uniform densities on [0,0.01] and [0,1] separately for each input by marginal likelihood. Treat means as independent for this fit. Retain the uniform prior baseline. Report equal-tail 95% plug-in intervals for slab means. Weight uncertainty and spatial correlations are omitted. No use of the target distribution for tuning.
4. Save 32 × 6 × 4 × 2 = 1536 paired rows, one per geometry, including the two estimator scores, fitted weight and observation digest. Report per-scene means, pooled coverage below true slab mean 0.01 and for the remaining means, and mean interval score. For [L,U] and target y the score is U−L + 40 max(0,L−y,y−U). Lower is better. Empty strata have zero counts and unknown ratios. No interval claims apply to individual voxels.

## Decision fixed in advance

Only the four-reading matched condition decides whether to advance the sparse method. Use equal weights across the five structured scenes within each seed. Compute voxel RMSE after broadcasting estimates within slabs. Primary gain is uniform-prior RMSE minus sparse-prior RMSE on those same observations. Resample complete seed clusters 4000 times with the protocol seed, shared draws across contrasts. Take interpolated 2.5% and 97.5% percentiles. Require all of the following.

- The lower endpoint for structured gain exceeds zero.
- On the uniform scene the lower endpoint for gain is at least −0.002.
- Across all six scenes both true-mean strata have data and sparse posterior coverage between 0.90 and 0.99 inclusive.

This is an engineering screen. A failure retains the original reference even if average error improved. No threshold tuning or replacement of opened samples. Separate exploratory contrasts compare column RMSE minus four-layer RMSE under each estimator, and estimator gains at each geometry in every condition. These comparisons use the same paired procedure without multiplicity adjustment. They cannot select a physical observation strategy. Save scores, provenance, resource usage, decisions and complete checksums. Missing or invalid rows invalidate the study. Reordering cannot change the decision.
