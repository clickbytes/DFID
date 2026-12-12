# C3 · Detector sampling under noise and a fixed field budget

The 64² detector had lower error than the 16² detector in every paired cluster at zero noise. At each sampled positive noise level, the 64² detector had higher error in every cluster. This reversal applies to the tested simulator, allocation and estimator. It does not locate a crossing or establish a real instrument requirement.

The [frozen protocol](NOISE-PROTOCOL.md) specifies six synthetic scene families, 32 fresh seeds and 4,608 scores. Each design receives 1,024 budget units across the whole field. At K = 4 and side 64, 16,384 readings spend 819.2 units on setup, leaving 0.0125 exposure units per reading. At K = 4 and side 16, 1,024 readings spend 51.2 units on setup and receive 0.95 units each. The model's read variance scales inversely with squared exposure.

Mean gain is coarse minus fine RMSE. The cluster average includes the five structured scenes. Positive counts apply to the paired cluster mean.

| Unit-exposure reference SD | K = 1 mean gain | Positive clusters | K = 4 mean gain | Positive clusters |
|---:|---:|---:|---:|---:|
| 0 | +0.000607 | 32/32 | +0.001908 | 32/32 |
| 0.005 | −0.001591 | 0/32 | −0.160961 | 0/32 |
| 0.02 | −0.024700 | 0/32 | −0.385506 | 0/32 |
| 0.05 | −0.098092 | 0/32 | −0.400272 | 0/32 |

See the [design and scene summaries](../sim/evidence/noise-v1/summary.json) for the intermediate 32² detector, individual scenes and minimum cluster gains. The [full scores](../sim/evidence/noise-v1/scores.json) retain the uniform control. The intervals, correlated errors, scene transfer and physical gates are outside this run. For a finer sweep near zero, freeze fresh cases and vary setup and read cost separately before drawing conclusions about the crossover.

From a built checkout, run the following commands with a fresh output directory.

```sh
./sim/dfid experiment noise --output sim/runs/noise
(cd sim/runs/noise && sha256sum --quiet -c SHA256SUMS)
python3 sim/tests/noise.py
```

The Python audit recomputes the exposure and variance identities, verifies complete pairing and zero-noise controls, recomputes summaries and checks a full replay against the archived scores.

## Intermediate detector

The mean RMSE across structured scenes ranks 32² first among the three sampled detector sizes at K = 1 and reference SD 0.005. For the other five positive-noise settings, 16² ranks first.

| Reference SD | K | 16² | 32² | 64² |
|---:|---:|---:|---:|---:|
| 0.005 | 1 | 0.055205 | 0.054925 | 0.056796 |
| 0.005 | 4 | 0.034408 | 0.036125 | 0.195370 |
| 0.02 | 1 | 0.055904 | 0.058392 | 0.080604 |
| 0.02 | 4 | 0.039632 | 0.067972 | 0.425138 |
| 0.05 | 1 | 0.059519 | 0.073361 | 0.157611 |
| 0.05 | 4 | 0.059514 | 0.153022 | 0.459786 |

This descriptive ranking uses the opened C3 scores. The protocol's paired decision compares 16² and 64².
