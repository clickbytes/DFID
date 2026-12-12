# B2 capacity-aware projection tiling

## Preregistration

Use the existing [placement assumptions](../sim/protocols/placement-v1.json) with [the same accounting rules](PLACEMENT.md). The reference execution uses that file unchanged for the 64 KiB budget. For every run, replace only the local working budget with the indicated sweep value. All timings below refer to an uncalibrated model. There is no inference run, physical device measurement, architecture ranking or change to a scientific gate.

**Question.** Does choosing a tile width from the declared bank budget avoid whole-row rejection, and what are the modeled costs of the extra work requests? A local fit alone does not establish a lower completion time. Retain every outcome including no fit, a missed opportunity relative to a smaller tile, additional link traffic and a slower modeled completion.

1. Cross side lengths N in 16, 32, 64, 128 and 256 with K in 1 and 4 equal-depth averages. For each combination use 128 bytes as a no-fit control and 16, 64 and 256 KiB as working budgets. Side 256 is a logical workload only. Neither simulation arrays nor scientific observations are generated here.
2. Walk rows in y order. Within each, process contiguous x intervals of at most W columns. Clamp the final interval to the remaining width. Each column includes all N depth cells. Never split the reduction across tiles. A tile of w columns reads 8 N w bytes, performs (N + K) w arithmetic operations and writes 8 K w bytes. The full trace must cover each sightline exactly once. Reconcile all three totals against the full-row baseline.
3. For block size B, metadata bytes M and budget C, at most floor(C / (B + M)) blocks fit. Define W as the smaller of N and floor(floor(C / (B + M)) × B / (8 × (N + K))). A block can store both input and output payload. The model rounds each tile's payload up to whole blocks and charges metadata per block. Test W against the model's footprint, and W+1 when W < N.
4. Always replay unchanged full rows. For W > 0 also replay W, max(1, floor(W / 2)) and max(1, floor(W / 4)), once per distinct width. Keep fixed CPU, fixed local with fallback and adaptive placement on the same trace for each width. Charge dispatch, admission where requested, adaptive selection, link messages and transfer, coherence, metadata, bank service, computation and commit as defined in the placement study.
5. The preselected policy uses W with adaptive placement. At W = 0 it sends the original row through adaptive rejection and CPU fallback. Charge one additional `selection_ns` before the first tile to compute the width, even for an unchanged width or rejection. This is a declared cost assumption. The baseline uses adaptive placement at N without width selection. Compare end-to-end modeled time and link bytes against that baseline. A positive reduction means the adaptive width policy uses less of that resource. Report fixed-CPU full-row costs separately.
6. For comparison only, compute a hindsight minimum over adaptive schedules with the tested positive widths that fit, adding the same width-selection cost. Break equal-time ties in favor of the larger width. This oracle uses future simulated results and is unavailable to the selector. With no fit it is absent. Never use oracle results to retune W or rank hardware.

## Acceptance

Require coverage and accounting identities for every row, deterministic replay, exact matching of the previous full-row virtual costs at 64 KiB for 16–128, rejection of malformed assumptions and overflow, zero capacity rejections at each positive W, and complete rejection with CPU fallback for both local-aware policies on no-fit inputs. These are software checks independent of whether tiling helps. Preserve any unfavorable result. The next protocol must use fresh assumptions or sizes before testing changes motivated by this sweep.

## Replay and interpretation

Run from the sim directory after building the CLI. The test accepts an optional saved JSON path and compares it with a fresh deterministic replay. It also checks the previous [whole-row capture](../sim/evidence/placement-v1/projection.json) on the shared sizes, replays the ledger independently, and exercises a separate synthetic tie fixture.

```sh
mkdir -p runs
./dfid experiment tiling protocols/placement-v1.json > runs/tiling.json
python3 tests/volume_tiling.py runs/tiling.json
sha256sum protocols/placement-v1.json runs/tiling.json
```

The `dfid-volume-tiling/1` document includes the input digest, base parameters and one comparison per size, layer count and budget. Each comparison gives its actual `bank_working_bytes` override. The `candidates` entries summarize all tiles for a width. A nonzero remainder denotes the final shorter chunk in each row. Each candidate contains three `runs`. Their controller totals include the per-tile costs. Width selection occurs once outside those runs. Add `selection_ns` only when interpreting the preselected width or hindsight minimum. Row-level `adaptive_ns` and `oracle.adaptive_ns` already include this charge. The unmodified row reference is `row_adaptive_ns`. A null oracle means no positive width fits.

The declared geometry and bank assignment determine the schedule. Tile index modulo bank count selects the bank. Splitting a row can change bank occupancy. The selector assumes payload is already available in the assigned bank and that working space can be reused between tiles. This study excludes data redistribution, strided gather, address translation, detector acquisition and assembling partial result buffers. The kernel remains a set of independent column averages. The existing model charges commit, coordination and host movement inside that boundary. Selection, bandwidth and execution rates are hypothetical.

## Development replay, 2026-12-12

Preregistered at bd9ce15, SDK 10.0.405, Release. All 40 comparisons balanced work. In 12 cases partial rows fit and reduced modeled time under the given assumptions. In 18 the original row already fit. In 10 no column fit. The latter 28 cases incurred the extra 15 virtual ns of width selection without reducing link traffic.

| Side | Layers | Budget bytes | Selected width | Last chunk | Baseline adaptive ns | Selected ns | Oracle width | Oracle ns |
|---|---|---|---|---|---|---|---|---|
| 16 | 1 | 128 | 16 (fallback) | 16 | 6252 | 6267 | n/a | n/a |
| 128 | 4 | 65536 | 55 | 18 | 1811996 | 605402 | 55 | 605402 |
| 256 | 1 | 65536 | 28 | 4 | 13989916 | 5129003 | 14 | 4783905 |
| 256 | 4 | 65536 | 27 | 13 | 14152732 | 5007403 | 13 | 4917803 |

At side 128 with four layers, the width-55 chunks occupy at most 65376 bytes. All 384 tiles fit. The adaptive ledger moves 550912 link bytes instead of 17847296. At side 256 with four layers the selected width 27 covers each row with nine chunks of 27 and a tail of 13. Width 13, chosen only with hindsight, reduces virtual time further while increasing link and controller costs. The largest fitting width thus misses the fastest tested schedule in this case. No hardware ranking follows.
