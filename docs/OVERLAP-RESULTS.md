# C4 · Comparing fields with shared calibration

For the difference between two synthetic patch means, shared calibration cancels in proportion to overlap. Accounting for covariance shortened nominal 95% intervals while keeping empirical coverage near 95%. Treating the two means as independent gave increasingly wide intervals relative to the correctly specified model.

The [frozen protocol](OVERLAP-PROTOCOL.md) used 64 readings per patch and 8,192 paired seed clusters. The true difference was 0.125. The shared Gaussian component affects only matched positions. The read-noise component is independent. With m matches, the covariance of the two means is m times the per-reading calibration variance divided by 64². Subtract twice that covariance from the sum of the two marginal variances.

| Shared positions | Independent coverage | Covariance-aware coverage | Covariance-aware width |
|---:|---:|---:|---:|
| 0/64 | 94.86% | 94.86% | 0.06198 |
| 16/64 | 97.25% | 95.01% | 0.05544 |
| 32/64 | 98.83% | 95.12% | 0.04801 |
| 48/64 | 99.84% | 95.29% | 0.03920 |
| 64/64 | 100.00% | 95.23% | 0.02772 |

The independence model always used width 0.06198. At full calibration overlap the covariance-aware width was 55.28% smaller. All five coverage checks passed. The two methods coincided at zero overlap. The earlier global-mean experiment observed undercoverage when it ignored shared error. The sign of the covariance contribution depends on the estimand. Here the two weights have opposite signs. See the [global-mean results](GLOBAL-CALIBRATION.md).

The [archive](../sim/evidence/overlap-v1) contains observed patch means, summaries and build metadata. The independent Python audit evaluates coverage from all 40,960 patch pairs using the analytic variance. Known variance and overlap are model inputs. This run leaves empirical calibration, scene-level intervals and physical gates open.

```sh
./sim/dfid experiment overlap --output sim/runs/overlap
(cd sim/runs/overlap && sha256sum --quiet -c SHA256SUMS)
python3 sim/tests/overlap.py
```
