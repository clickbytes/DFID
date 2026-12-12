# Synthetic depth and budget decision

Retain the uniform prior as the reference. The sparse candidate failed at least one criterion.

Matched four-layer RMSE gain on five structured scenes is 0.034254 [0.033559, 0.034926]. The uniform scene gives 0.000000 [0.000000, 0.000000].

- Positive lower bound on structured gain = True
- Uniform-scene margin met = True
- Both posterior coverage strata within bounds = False

## Estimator gain and coverage

Positive gain means lower voxel RMSE for the sparse estimator on identical observations. Coverage pools slab means across six scenes. Low means are below 0.01. Intervals condition on the fitted weight.

| Cost | Layers | Sparse weight | Structured gain [95%] | Baseline low | Sparse low | Baseline other | Sparse other |
|---|---:|---:|---|---:|---:|---:|---:|
| matched | 1 | 0.72172 | 0.004840 [0.004496, 0.005188] | 19.76 % | 41.00 % | 95.81 % | 65.19 % |
| matched | 4 | 0.78866 | 0.034254 [0.033559, 0.034926] | 10.16 % | 34.69 % | 95.67 % | 59.73 % |
| setup | 1 | 0.72572 | 0.005165 [0.004809, 0.005527] | 19.49 % | 40.99 % | 95.82 % | 64.69 % |
| setup | 4 | 0.79537 | 0.042118 [0.041315, 0.042908] | 9.26 % | 34.69 % | 95.56 % | 57.76 % |
| read | 1 | 0.72674 | 0.005253 [0.004892, 0.005618] | 19.42 % | 40.99 % | 95.82 % | 64.56 % |
| read | 4 | 0.81230 | 0.077545 [0.076377, 0.078708] | 6.56 % | 34.69 % | 95.15 % | 53.38 % |
| extra | 1 | 0.72172 | 0.004840 [0.004496, 0.005188] | 19.76 % | 41.00 % | 95.81 % | 65.19 % |
| extra | 4 | 0.72262 | 0.009528 [0.009216, 0.009812] | 16.16 % | 34.73 % | 95.92 % | 71.71 % |

## Exploratory depth contrasts

Positive gain favors four layers over one for the same estimator. The extra condition spends four times as much on four layers. The other conditions hold total budget fixed. Intervals resample whole seeds without multiplicity adjustment.

| Cost | Uniform prior gain [95%] | Sparse prior gain [95%] |
|---|---|---|
| matched | -0.026639 [-0.027488, -0.025745] | 0.002775 [0.002172, 0.003385] |
| setup | -0.036465 [-0.037337, -0.035547] | 0.000487 [-0.000073, 0.001054] |
| read | -0.079059 [-0.080044, -0.078007] | -0.006766 [-0.007239, -0.006291] |
| extra | 0.015233 [0.014551, 0.015960] | 0.019921 [0.019211, 0.020647] |

This Gaussian proxy has no physical detector calibration. The fitted weights describe synthetic inputs. Individual voxel depths remain unresolved.
