# DFID.Sim 0.4.0 preview 1 · What does a finer grid buy?

**Decision.** Keep detector sampling and output size as separate controls. For a fixed set of readings, copying estimates onto a finer grid preserved every error. Finer detector sampling improved reconstruction in all 80 structured comparisons at the two depth settings. Even perfect measurements left depth ambiguous.

This preview covers C1 and C2 of the [research programme](RESEARCH-PROGRAMME.md). The [protocol](RESOLUTION-PROTOCOL.md) was frozen at `3f64b27` before the [original run](../sim/evidence/resolution-v1/experiment.json) at `0804bf7`. All eight [pilot checks](../sim/evidence/resolution-v1/validation.json) passed. The [0.3.0 uncertainty and CPU limitations](SPRINT-V03.md) still apply.

## C1 · Output grid versus detector

A single synthetic 64³ emission-time field supplied each paired comparison. Each cell represents dimensionless density in the fictional 1 ly cube at 1,000 ly. A detector returns one exact mean per transverse pixel and depth interval. The estimator sees only those readings. We scored the replicated estimates on the original 64³ field. No priors on neighbouring pixels, noise, missing data or exposure limits enter this pilot.

Mean voxel RMSE across five structured scenes and eight seeds per scene, rounded to eight decimals. K denotes depth intervals per ray.

| K | Detector side | Output 16³ | Output 32³ | Output 64³ |
|---|---|---:|---:|---:|
| 1 | Fixed at 16 | 0.05586032 | 0.05586032 | 0.05586032 |
| 1 | Matches output | 0.05586032 | 0.05540430 | 0.05528373 |
| 4 | Fixed at 16 | 0.03394817 | 0.03394817 | 0.03394817 |
| 4 | Matches output | 0.03394817 | 0.03243385 | 0.03201940 |

Each pair of rows shares its first column. Moving from 16² to 64² detector pixels multiplies readings by 16 for a given K. The relative reduction in mean error was 1.03% at K = 1 and 5.68% at K = 4. A four-layer detector also spends four times as many readings as a one-column detector of the same size. These results cannot establish equal-cost superiority.

| Scene | K = 1 reduction | K = 4 reduction |
|---|---:|---:|
| Gaussian cloud | 0.76% | 4.50% |
| Filaments | 0.98% | 6.11% |
| Overlapping clouds | 2.41% | 7.22% |
| Moving cloud | 0.76% | 5.29% |
| Multiple components | 0.88% | 5.80% |

The uniform control had maximum RMSE below 6 × 10⁻¹⁶. All [480 rows](../sim/evidence/resolution-v1/scores.json) satisfy the fixed-data and nested-grid checks. The fixed result follows from replication. The nested result follows from minimising squared error within each block. This checks implementation and quantifies the effect for these scenes. It gives no general resolution limit for other estimators.

## C2 · A constructive depth ambiguity

For a 16-cell ray with mean 0.5, `1111111100000000` and `0000000011111111` agree in one column. Four depth readings distinguish them. But `1100110011001100` and `0011001100110011` still agree in all four layers. Every corresponding cell differs.

Each of K slabs contains t cells and exactly m ones. Independent choices of occupied positions give **binomial(t, m) raised to K** profiles per ray. The following counts require half occupancy in every measured slab.

| Ray length | One column | Four slabs |
|---:|---:|---:|
| 16 | 12,870 | 1,296 |
| 32 | 601,080,390 | 24,010,000 |
| 64 | 1,832,624,140,942,590,534 | 27,435,582,641,610,000 |

All [24 pairs](../sim/evidence/resolution-v1/witnesses.json) projected to the expected readings on every ray. Empty and full profiles were unique. At 25% and 50% occupancy, four readings reduced the number of possibilities while retaining distinct witnesses. The half-full one-column pair separated under four readings at every size. Counts describe a single binary ray. Real-valued density and spatial constraints change the solution set.

## Reproduce from the checkout root

Use .NET 10 and Python 3.10 or later. Choose a fresh directory.

```sh
./sim/verify.sh
./sim/dfid experiment resolution --output sim/runs/resolution
(cd sim/runs/resolution && sha256sum --quiet -c SHA256SUMS)
cat sim/runs/resolution/validation.json
python3 sim/tests/resolution.py --full
```

The [independent audit](../sim/tests/resolution.py) checks all keys and decisions, verifies hashes, and enumerates all 65,536 length-16 binary rays. It computes block residuals directly from the raw fine grid exported by the existing simulator. Routine verification samples one raw field and compares every score with the archive within 1e-12. The full audit checked all 48 fields. It shares the scene generator with the CLI. Build metadata and binary hashes can differ on replay.

## Next decision

Freeze C3 before opening new cases. Vary noise under a fixed total exposure, retain the single-column baseline, and test whether the small C1 gains survive. Reserve fresh scenes and evaluate interval coverage separately by density and scene. C3–C8 remain open. No astronomical observation, hardware comparison or physical feasibility gate was tested.
