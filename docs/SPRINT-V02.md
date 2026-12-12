# DFID.Sim v0.2 · Depth, precision and machine costs

**Decision.** Keep one column average as the reference. Four ideal depth averages improved reconstruction at equal noise per reading. Matching total precision reversed that improvement. Require an explicit measurement budget before selecting an acquisition strategy. The platform comparison remains open.

## Reproduce from the repository root

Use Linux, the .NET 10 SDK, Python 3.10+ and GNU command-line tools. Use fresh output directories. Optional reference checkouts, network data and accelerators are unnecessary.

```sh
python3 tools/check_docs.py
python3 tools/check_references.py
./sim/verify.sh
./sim/dfid experiment run --universe gaussian-cloud --grid 64 --distance 1000ly \
  --noise 0.05 --machine cpu-reference --repetitions 10 --seed 42 --output sim/runs/example
(cd sim/runs/example && sha256sum --quiet -c SHA256SUMS && cat REPORT.md)
./sim/dfid experiment infer sim/runs/example/observations.json > sim/runs/blind.json
./sim/volume.sh runs/replication
```

The example writes trial one in the requested directory and later trials in repeat-002 through repeat-010. Seeds increase by one. The default destination is results in the caller's directory. The replication script resolves paths from sim and checks both studies plus placement. Compare scores and decisions across runs. Timing, binary digests and provenance depend on the build and host.

## What runs

```mermaid
flowchart TD
    G[Generate emission-time density] --> O[Project and add noise and masks]
    O --> I[Infer from observations alone]
    I --> U[Report uncertainty and ambiguity]
    G --> E[Score against withheld truth]
    U --> E
    E --> P[Compare paired seed clusters]
    P --> C[Check matched total precision]
    W[Grid and measurement count] --> T[Logical projection trace]
    T --> V[Replay virtual profiles]
    T --> L[Check local capacity and traffic]
    H[Independent integer CPU benchmark] --> F[Test prediction on unseen sizes]
    C --> D[Review evidence and limitations]
    V --> D
    L --> D
    F --> D
```

| Work | Implementation | Evidence |
|---|---|---|
| A1 | [CPU layouts and virtual memory hierarchy](MEMORY.md) | [Raw CPU samples](../sim/evidence/memory-a1/capture.json) |
| A2 | [Six synthetic fields at emission time](VOLUME.md) | [Paired study](../sim/evidence/volume-v1/REPORT.md) |
| A3 | [Blind reconstruction](VOLUME-INFERENCE.md) and [Gaussian confidence sets](MEASUREMENT-INTERVAL.md) | [Independent follow-up](../sim/evidence/coverage-v1/REPORT.md) |
| A4 | [Optional upstream contracts](UPSTREAM-CONTRACTS.md) | [Nine pinned references](references.json) |
| A5 | [Study design](VOLUME-PROTOCOL.md), [precision control](COVERAGE-CONTROL.md) and [placement](VOLUME-PLACEMENT.md) | [Independent checks](../sim/verify.sh) and [placement output](../sim/evidence/placement-v1/projection.json) |

## What survives the controls

The fictional cube spans 1 ly at 1000 ly. Each ray has N unknown dimensionless densities. K observed disjoint averages supply K independent linear constraints. At N = 64 this leaves 63 or 60 unconstrained directions for complete one- or four-layer inputs. The estimator broadcasts one representative mean through each layer. Missing measurements stay null. The synthetic time offsets describe the emission epoch. No present-state forecast is evaluated.

The [matrix](../sim/evidence/volume-v1/validation.json) contains 1,200 pairs from six scenes, four sizes (16³ through 128³), five noise levels and ten shared seed clusters. The three virtual profiles reuse those pairs, producing 3,600 rows from 24 schedules. At noise SD 0.05 mean voxel RMSE across five structured scenes fell from 0.073075 to 0.057429. The paired reduction was 0.015646 with a 95% bootstrap interval of [0.014667, 0.016621]. The uniform scene is a control.

The [follow-up](../sim/evidence/coverage-v1/validation.json) used 40 new seeds at 32³. Positive gain means lower voxel RMSE than a single reading at SD 0.05. Intervals resample seeds together across scenes.

| Four independent readings | RMSE gain | 95% interval |
|---|---:|---:|
| SD 0.05 each | +0.014730 | [0.013931, 0.015456] |
| SD 0.10 each | −0.027113 | [−0.028055, −0.026250] |

Averaging four independent readings at SD 0.10 gives SD 0.05. This matches the variance of the column average. It leaves photon costs, physical tracers and detector response unspecified.

Across all six follow-up scenes, the four-layer nominal 95% posterior intervals at SD 0.05 covered 16.32% of true means below 0.01 and 95.97% elsewhere. A uniform prior on bounded means performed poorly near zero. Separate confidence sets based on the known Gaussian noise covered 95.12% overall, counting empty sets as misses. Both calculations concern layer means. Individual voxels remain ambiguous.

## Machine decision

- The [host record](../sim/evidence/volume-v1/performance.json) measured 10.72 s for the paired science loop including garbage collection and progress output. Process peak through sampling was about 192 MiB. File export and virtual replay are outside the loop.
- Five of six integer CPU layout models passed the timing threshold. AoS column errors reached 39.63%, 31.63% and 24.26% on the three held-out sizes. The overall screen failed. SoA column time rose from 0.997 to 2.580 ns per voxel between sides 124 and 128 while plane traversal stayed near 0.575. The cause of the earlier side-16 discrepancy remains unresolved.
- In the virtual placement study a four-layer 64³ projection saved 2,228,224 link bytes with local execution. At 128³ each tile required 152,064 bytes against a 65,536-byte bank limit. All 128 tiles fell back to the CPU, adding 2,048 link bytes. No GPU or near-memory device was measured.

## Next experiments

Freeze fresh seeds before testing a sparse prior against both precision budgets. Keep coverage stratified near zero. Independently vary tile size at fixed volume and charge per-tile overhead. Test padded strides on new CPU sizes before attributing timing changes to cache conflicts. Keep the opened samples for regression. No scientific P gate changes here.
