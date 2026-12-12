# C6 · Forecast uncertainty from emission to a reference year

For the synthetic tracer, omitting acceleration variance gave 17.04% empirical coverage at the 1,000-year horizon. Including the specified variance gave 95.12% coverage with an interval about 9.34 times wider. Both arms share the same point forecast. The widening reflects the uncertainty assigned to the tracer's evolution.

The [frozen protocol](EPOCH-UNCERTAINTY-PROTOCOL.md) used 8,192 paired cases at five horizons. The interval includes Gaussian measurement error in initial position and velocity. The complete model adds independent acceleration variance multiplied by one quarter of elapsed time to the fourth power.

| Elapsed years | Target year | RMSE | Reduced coverage | Complete coverage | Complete width |
|---:|---:|---:|---:|---:|---:|
| 0 | −1000 | 0.01990 | 95.25% | 95.25% | 0.07840 |
| 10 | −990 | 0.01991 | 95.32% | 95.32% | 0.07842 |
| 100 | −900 | 0.02103 | 94.67% | 95.28% | 0.08315 |
| 300 | −700 | 0.05086 | 66.72% | 95.32% | 0.20179 |
| 1000 | 0 | 0.49797 | 17.04% | 95.12% | 1.97130 |

All controls passed. The two intervals coincide at the emission epoch. Year 0 represents a requested reference epoch, and its result is conditional on the specified toy dynamics. No external data or calibrated acceleration model was used. The result gives no forecast horizon for a real environment.

From a built checkout, run the following commands with a fresh output directory. The [archive](../sim/evidence/epoch-uncertainty-v1) preserves the observations, scoring truth and both arms' metrics.

```sh
./sim/dfid experiment epoch-uncertainty --output sim/runs/epoch
(cd sim/runs/epoch && sha256sum --quiet -c SHA256SUMS)
python3 sim/tests/epoch_uncertainty.py
```
