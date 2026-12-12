# DFID.Sim 0.3.0 · What does depth cost?

**Decision.** Keep the single-column measurement and the uniform prior as references. Four layers can reduce error when the observation budget increases. The sparse prior often reduced voxel error but gave unreliable uncertainty estimates. Keep it experimental. Use a plane traversal as the first CPU implementation to test on another host. Hardware ranking remains open.

The study uses synthetic dimensionless fields in a fictional 1 ly cube at a centre distance of 1000 ly. The states are sampled at emission. The six [scene definitions](VOLUME.md) and [time conventions](TEMPORAL-RECONSTRUCTION.md) carry over from [v0.2](SPRINT-V02.md). Equal-depth averages are idealized measurements. No acquisition technology, remote present state, physical mass or equivalence to the GERG SOL-500 region is established.

## One run

Use Linux with .NET 10 SDK and Python 3.10+ for the full verification. Run from the checkout root and choose a new output directory. Submodule checkouts are optional.

```sh
./sim/verify.sh
./sim/dfid --version
./sim/dfid experiment compare --universe all --grid 256 --distance 1000ly \
  --budget 1 --reference-sd 0.05 --setup 0.05 --read-fraction 0.25 \
  --bank-bytes 65536 --seed 42 --output sim/runs/example-03
(cd sim/runs/example-03 && sha256sum --quiet -c SHA256SUMS && cat REPORT.md)
./sim/dfid experiment planes sim/runs/example-03/config.json sim/runs/science-only
cmp sim/runs/example-03/scores.json sim/runs/science-only/scores.json
```

The example spends the same total budget on each geometry. The resource curve below holds the single-column budget fixed and varies only the four-layer budget. For a cost preview alone use `./sim/dfid experiment allocation 0.05 0.05 0.25 1`.

```mermaid
flowchart TD
    A[Scene and emission epochs] --> B[Generate one plane at a time]
    B --> C[One or four averages]
    D[Exposure and setup costs] --> C
    C --> E[Independent fits to each array]
    E --> F[Regenerate planes for scoring]
    B --> F
    F --> G[Separate depth loss and mean error]
    G --> H[Compare paired seed clusters]
    C --> I[Test shared calibration error]
    J[Grid and local bank size] --> K[Virtual placement and traffic]
    L[Dense CPU input] --> M[Time traversal alternatives]
    H --> R[Review uncertainty and cost]
    I --> R
    K --> R
    M --> R
```

- **config.json** is a reusable scientific configuration. The application stores observation and density digests, scalar estimates of error, interval counts and the fitted prior weights in **scores.json**. Raw arrays remain transient. For individual raw inputs through side 128, use [the dense run and blind inference commands](../sim/README.md).
- **experiment.json** records cost allocations, configuration digest, synthetic provenance, runtime and binary identifiers. **performance.json** measures host phases through scientific evaluation. **placement.json** contains the separate virtual replay and its assumptions. Changing bank capacity must preserve the scientific results.
- **validation.json** checks the two density passes, error decomposition and projection allocation. The allocation criterion applies only at side 256. Passing those checks says nothing about statistical coverage. **REPORT.md** and **SHA256SUMS** finish the run.

## B1 and B3 · Accuracy and uncertainty disagree

The [frozen factorial study](DEPTH-BUDGET-PROTOCOL.md) used 32 new seeds and 1,536 cells. The [cost model](OBSERVATION-BUDGET.md) accounts for setup and two forms of Gaussian variance. The [sparse model](SPARSE-INFERENCE.md) fits a mixture weight separately for every observed array. Both estimators see identical measurements. The signed gain is reference error minus candidate error.

At matched precision with four layers, the mean RMSE over five structured scenes fell from 0.099127 to 0.064873. The reduction of 0.034254 had a paired 95% interval of [0.033559, 0.034926]. The uniform scene showed zero average change. The multi-component scene worsened from 0.084165 to 0.092145. Across the six scenes the empirical coverage of nominal 95% intervals failed the required 90–99% range.

| True slab mean | Uniform coverage | Sparse coverage | Uniform interval score | Sparse interval score |
|---|---:|---:|---:|---:|
| Below 0.01 | 10.16% | 34.69% | 0.44455 | 0.02413 |
| At least 0.01 | 95.67% | 59.73% | 0.37558 | 1.05927 |

Lower interval score is better. The sparse estimator gave a worse score away from zero. The [original report](../sim/evidence/depth-budget-v1/REPORT.md) and [full decision](../sim/evidence/depth-budget-v1/validation.json) retain the failed screen. The reference prior itself substantially undercovers near zero. For known independent Gaussian measurement errors, report [measurement confidence sets](MEASUREMENT-INTERVAL.md) separately from posterior intervals.

## B9 · Which budgets improved reconstruction?

In the [resource curve](BUDGET-CURVE.md) the reference uses one reading at budget 1. Setup costs 0.05 per reading and the read term accounts for 25% of variance at unit exposure. The table shows selected rows from [all nine budgets and six scenes](../sim/evidence/budget-curve-v1/REPORT.md). Gains compare K = 1 to K = 4 within each estimator. Lower bounds use a shared approximate one-sided 95% bootstrap adjustment across 18 contrasts and 40 new seed clusters.

| Four-layer budget | Uniform gain | Lower bound | Sparse gain | Lower bound |
|---:|---:|---:|---:|---:|
| 1.00 | −0.078967 | −0.079732 | −0.006150 | −0.006915 |
| 1.25 | −0.050352 | −0.051117 | −0.001821 | −0.002586 |
| 1.50 | −0.032843 | −0.033608 | +0.002010 | +0.001245 |
| 87/55 | −0.028505 | −0.029270 | +0.003142 | +0.002377 |
| 2.50 | −0.001141 | −0.001906 | +0.012546 | +0.011781 |
| 3.00 | +0.006178 | +0.005413 | +0.015863 | +0.015098 |
| 4.00 | +0.015045 | +0.014280 | +0.020271 | +0.019506 |

The first sampled positive lower bounds occurred at 3 for the uniform reference and 1.5 for the experimental mixture. At 87/55 the variance of the four-reading average matches the column variance. Matching that scalar precision does not ensure a smaller voxel error. The grid establishes neither a continuous threshold nor a universal improvement for every scene.

## B5 and B8 · Memory and information loss

[Plane generation](VOLUME-PLANES.md) holds a plane and reusable shape profiles. The first pass projects both geometries. The second regenerates the same density in the same order and directly scores voxel residuals. For a piecewise constant estimate, voxel MSE equals the MSE remaining with perfect slab means plus the error in estimated means. The [pilot](../sim/evidence/planes-v1/REPORT.md) at 256³ agreed to within 2.1 × 10⁻¹⁶ absolute. Its one shared seed supports an execution check. Even noiseless means leave within-layer arrangements unresolved.

One dense double input would occupy 128 MiB. Maximum managed allocation during noiseless projection was about 5 MiB. The initial whole process peaked near 267 MiB. Compact scoring fits once, processes scalar interval endpoints immediately and retains just the means needed for replay. On five fresh paired launches of all six scenes, external peak resident memory fell from 266.38–266.83 MiB to 104.74–105.07 MiB. All five pairs had byte-identical scores and decisions. See [process-level protocol and build IDs](PLANE-MEMORY.md) and [capture](../sim/evidence/plane-memory-v1/capture.json). These are host observations. They provide no portable upper bound.

## B2, B4 and B7 · Virtual admission and CPU traversal

| Question | Result | Evidence |
|---|---|---|
| Can a 64 KiB bank admit a smaller request? | At 128³ and K = 4, splitting each row into 55, 55 and 18 columns eliminated capacity fallback. The adaptive model saved 17,296,384 link bytes over full-row adaptive placement. | [Virtual controls](TILING.md) and [40 configurations](../sim/evidence/tiling-v1/sweep.json) |
| Does that width help a sequential CPU? | All eight primary tests slowed down by 1.03–34.97%. Both duplicate-width controls passed. | [B4 measurements](HOST-TILING.md) |
| Does plane order help the same kind of projection? | All eight fresh primary comparisons passed. Paired median reductions ranged from 10.81% to 41.16%. | [B7 measurements](HOST-LOCALITY.md) |

The two CPU experiments used separate paired runs on one pinned Intel i7-11800H core. Within each experiment numerical output had to match a scalar oracle bit for bit. B7 starts with a resident dense buffer. It excludes scene generation, hashing, inference and export. The evidence cannot rank CPU, GPU or near-memory hardware.

## B6 · Shared calibration error

The [global-mean diagnostic](GLOBAL-CALIBRATION.md) introduced one Gaussian offset shared by every reading in an exposure. Its variance survives averaging. For 600 fresh clusters with K = 4, treating all readings as independent produced 424/600 hits (70.67%). Including the covariance gave 570/600 (95.00%). For K = 1 the counts were 441 and 572. The [report](../sim/evidence/global-calibration-v1/REPORT.md) concerns the unbounded mean of the entire synthetic volume. It does not repair the B1 posterior intervals for individual layers.

## Reproduce and continue

```sh
python3 tools/check_docs.py
python3 tools/check_references.py
./sim/verify.sh
./sim/depth.sh runs/repeat-03
```

The script repeats B1/B3, B5, B6, B9 and virtual B2. It reads paths relative to sim. Routine verification audits archived B4, B7 and B8 samples without collecting new hardware measurements. A negative scientific decision can be the correct reproducible outcome. Older captures identify their original builds in each record. The release executable reports 0.3.0.

Keep the opened seeds and CPU dimensions for regression. A useful next test would reserve new scene families and correlate errors across partially overlapping observations. Require interval coverage by density stratum and scene before changing the estimator. Test the CPU traversal on a second machine before making a portability claim. All optional physical gates remain open.
