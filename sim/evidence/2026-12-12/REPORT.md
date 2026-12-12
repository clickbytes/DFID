# DFID.Sim local experiment

Replay revision `939a3750778c04aa5ca8479619162305c82b30d2`, local changes = False. See source.sha256 and SHA256SUMS.
S03 holdout split. M06 and the archived S03 holdout were collected at 8a7da39. Replay does not add independent evidence.

## Synthetic depth and instrument checks

| Method | Seed clusters | Brier | Gain and 95% interval | Abstention |
|---|---:|---:|---|---:|
| image | 200 | 0.25000 | 0.00000 [0.00000, 0.00000] | 100.0% |
| probe | 200 | 0.12146 | 0.12854 [0.11699, 0.13940] | 0.0% |
| shuffled | 200 | 0.38103 | -0.13103 [-0.15425, -0.10965] | 0.0% |

S03 at SD 0.5 passed. S04 control pass = True. The noise likelihood matches the synthetic generator. No transfer to sky data was tested.

## Additional controls

On hand-written test inputs S05 first fails at 2 years and S06 returns STABLE. Neither result is an astronomical estimate.
S07 NO_GO for LGLBS HI strict M31 moment 1. UNVERIFIED_DATA_LICENSE, MISSING_CALIBRATION, TRACERS_NOT_DISTINCT, UNVERIFIED_HOLDOUT_LINEAGE, MISSING_RESIDUAL_INPUT_DIGEST, MISSING_APPROVAL.

## Sequential projection timing

| Split | Side | Prediction ns | Median ns | Median absolute percentage error |
|---|---:|---:|---:|---:|
| training | 16 | 2612.6 | 1905.7 | 37.10% |
| training | 32 | 20829.7 | 21115.5 | 1.35% |
| training | 64 | 166352.6 | 164070.0 | 1.40% |
| training | 128 | 1329681.1 | 1848562.0 | 28.07% |
| holdout | 48 | 70220.1 | 67385.0 | 4.21% |
| holdout | 96 | 561119.5 | 512370.0 | 9.72% |

M06 screen pass = True. Peak process memory was 56553472 bytes. This screen applies only to the timed kernel.

## Virtual acquisition

| Service model | Policy | Dropped frames | Peak frames | p95 latency ns |
|---|---|---:|---:|---:|
| synthetic-cpu | regular | 0 | 1 | 9006 |
| synthetic-cpu | burst | 0 | 4 | 26880 |
| synthetic-cpu | storage_fault | 7 | 4 | 462054 |
| synthetic-accelerator | regular | 0 | 1 | 47598 |
| synthetic-accelerator | burst | 21 | 4 | 181248 |
| synthetic-accelerator | storage_fault | 7 | 4 | 500646 |
| Sequential CPU p10 | regular | 0 | 1 | 23971 |
| Sequential CPU p10 | burst | 12 | 4 | 83201 |
| Sequential CPU p10 | storage_fault | 7 | 4 | 477019 |
| Sequential CPU median | regular | 0 | 1 | 24164 |
| Sequential CPU median | burst | 12 | 4 | 83136 |
| Sequential CPU median | storage_fault | 7 | 4 | 477212 |
| Sequential CPU p90 | regular | 0 | 1 | 24932 |
| Sequential CPU p90 | burst | 13 | 4 | 90584 |
| Sequential CPU p90 | storage_fault | 7 | 4 | 477980 |
| Sequential CPU model | regular | 0 | 1 | 23878 |
| Sequential CPU model | burst | 12 | 4 | 82178 |
| Sequential CPU model | storage_fault | 7 | 4 | 476926 |

The burst policy quadruples offered load. A fault stalls the writer on the first frame.
Placement comparison status is WITHHELD. CPU times are repeated service assumptions from the archived host, not measured acquisition latency.

CPU stream status is CPU_KERNEL_ONLY. Latencies exclude dropped frames. Storage and all concurrent profiles use illustrative parameters.

## Decision

No second calibrated platform or measured storage costs. Withhold architecture ranking.
