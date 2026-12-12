# Projection placement and capacity sensitivity

For a fixed logical projection, how much traffic can a local engine avoid, and when does its working set exceed the bank budget? This experiment uses synthetic rates and the existing [placement model](../sim/src/Machine/PlacementStudy.cs). It runs no scene generator or measured kernel. All durations below are virtual nanoseconds. Hardware rankings remain withheld.

## Reproduce from sim

```sh
dotnet build -c Release
mkdir -p runs
./dfid experiment placement protocols/placement-v1.json > runs/placement-review.json
python3 tests/volume_placement.py
sha256sum protocols/placement-v1.json runs/placement-review.json
```

The [protocol](../sim/protocols/placement-v1.json) fixes the base architecture. The [experiment](../sim/src/Cli/PlacementExperiment.cs) reuses the logical float64 workload of the volume pilot. For each side N in 16, 32, 64 and 128, K equals 1 or 4 depth averages. A trace contains N independent row tiles. Each reads 8N² bytes, performs N² additions and KN normalizations and writes 8KN bytes. Every policy and rate variant receives the same trace within a row. The repeated SHA-256 covers the serialized trace. Observation noise, masks, reconstruction, host I/O, cache layout, power, and the detector pipeline are outside this model.

## How to read the output

- The fixed CPU policy sends all work to the host. The fixed local policy tries each tile at its assigned bank. The adaptive policy compares earliest modeled completion times and pays the controller selection cost. Local capacity rejection falls back to the CPU with rejection control and metadata costs. A deliberate host choice on a feasible tile is counted separately.
- Local footprint equals the ceiling of per-tile read plus write bytes divided by block size, multiplied by block size plus metadata per block. The bank budget limits a single tile. Tiles are neither split nor placed across multiple banks. A negative margin indicates a capacity barrier for this tiling.
- Signed link savings equal fixed CPU link bytes minus the policy's link bytes at matching rates. Savings include control, coherence and commit traffic. Metadata is local memory traffic. Crossing fewer bytes does not guarantee a shorter schedule.
- Each report sums link, memory, compute, commit and controller service separately. Concurrent service overlaps, so their sum generally differs from elapsed time. The shared link and controller serialize, the CPU reserves its engine for each host tile, and a bank reserves its engine for the entire tile service. The maximum of these four resource demands, using the busiest bank, bounds elapsed time from below for that assignment. N divided by this bound is an optimistic throughput ceiling in tiles per virtual ns. The CPU may also be constrained by bank conflicts and launch delay.
- One resource group changes at a time. Double link bandwidth, double per-bank memory bandwidth, or double arithmetic throughput of both engine types. Message latency, control, admission, capacity and commit costs stay fixed. Adaptive decisions are recomputed. The largest positive reduction from the policy's base elapsed time labels its modeled bottleneck among these three interventions. Equal maxima return `tie`. Without a positive reduction the label is `no-positive-reduction`. Fixed overheads and untested interventions can dominate. A policy change can also influence the sensitivity.

## Development record, 2026-12-12

The two-bank base configuration has 65536 bytes of working space per bank. Each managed block uses 256 payload bytes and 32 metadata bytes. The fixed local and adaptive policies selected the same targets on these eight traces. Both rejected every tile at side 128, costing 16 extra link bytes per rejected tile. The fixed CPU durations include initial dispatch. Adaptive selection adds controller time even on rejected tiles.

| N | K | Tile footprint B | Local fallbacks | Link bytes saved vs CPU | CPU ns | Fixed local ns | Adaptive ns |
|---|---|---|---|---|---|---|---|
| 16 | 1 | 2592 | 0 | 34816 | 5720 | 1847 | 1862 |
| 16 | 4 | 2880 | 0 | 40960 | 6360 | 2056 | 2071 |
| 32 | 1 | 9504 | 0 | 270336 | 32200 | 10475 | 10490 |
| 32 | 4 | 10368 | 0 | 294912 | 34760 | 11325 | 11340 |
| 64 | 1 | 37440 | 0 | 2129920 | 228936 | 75244 | 75259 |
| 64 | 4 | 39168 | 0 | 2228224 | 239112 | 78607 | 78622 |
| 128 | 1 | 148608 | 128 | −2048 | 1767176 | 1771277 | 1771292 |
| 128 | 4 | 152064 | 128 | −2048 | 1807880 | 1811981 | 1811996 |

The fixed CPU schedule responded most to link bandwidth for all eight traces. Local and adaptive policies responded most to bank bandwidth for sides up to 64 and to link bandwidth after the fallback at 128. For example, at N = 64 and K = 4 the fixed local elapsed reductions were 1155 ns for link, 19584 ns for memory and 17408 ns for compute. A follow-up should vary tile boundaries with explicit extra metadata and scheduling charges before drawing conclusions about larger grids. The [M06 timing screen](M06.md) concerns a different integer kernel and cannot calibrate these durations.

The [independent checks](../sim/tests/volume_placement.py) reconstruct the logical trace digest, capacity, traffic, service terms and fixed CPU duration. They exercise equal sensitivity and zero improvement, reject invalid settings and detect overflow. Release build on .NET 10.0.16 produced the following SHA-256 digests.

- Protocol `6c227701947d53e7dea647ff72dd6af9e349e2938c9f682e52a61730c9f28926`
- JSON including final newline `f4d3a026e7f13335221c25f1332fd7f65ccb1a88ac0b5d83718dc80b9cc88d57`
