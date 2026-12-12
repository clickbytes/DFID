# A1 projection layout and cache experiment

## Preregistration

[Protocol v1](../sim/protocols/memory-v1.json) and the [virtual cache profile](../sim/protocols/memory-cache.json) are fixed before collecting timings. The [M06 v1](M06.md) estimate overshot the archived median by 37% at side 16 and undershot by 28% at 128. Both are training sizes. Test whether stride and layout sensitivity could explain part of that discrepancy. Power-of-two plane strides can repeatedly map to a restricted set of cache indices. Check simulated misses and observed elapsed time per voxel for sides 16 versus 20 and 128 versus 124. Include contiguous plane and blocked order as controls, varying one scalar per voxel in dense and four-field representations. Treat this comparison as exploratory. No causal attribution follows from a timing difference alone.

- Use a single logical CPU with a recorded affinity mask, Release .NET 10, tiered compilation disabled, seed 37201, fully populated integer input, and preallocated output. Validate each pixel against an independent scalar sum. Exclude generation, allocation, validation, process startup and JSON. Include image initialization when required. For each of six variants warm up 12 times, then collect 41 wall times in randomized order within each repetition. Batch enough projections for at least 65536 voxels and divide by batch count. Keep all samples. Report CPU and wall time for the measurement phase separately.
- Train on 16, 20, 24, 32, 64, 80, 112, 124 and 128. Freeze all training medians before timing 40, 72 and 104. Neither of the original M06 held-out sides 48 and 96 is used. Interpolate median ns per voxel linearly between adjacent training sides separately for each representation and order. Compare with a baseline using the median training ns per voxel for that variant. No calibration of virtual cache or bank latencies from wall times.
- Primary decision per variant requires median absolute percentage error at most 20% at every new held-out side, and no reversal in predicted ordering for disjoint observed 10th to 90th percentile ranges across held-out sizes. The overall screen requires all six variants to pass. Retain all failures and reserve new sizes before altering the model. The six kernels execute on the host. No results about accelerator performance follow.

## Interface and scope

From the sim directory run the following deterministic diagnostics. The matrix checks every CPU variant against a dense scalar oracle and returns six cold-cache summaries. The inspect operation runs one virtual trace. Use a copy of the cache profile with `"warm": true` to prime it for one full invocation, reset counters and measure the next virtual invocation.

```sh
./verify.sh
python3 tests/memory.py
./dfid memory matrix 16
./dfid memory inspect 128 column soa protocols/memory-cache.json
```

The [recorded capture](../sim/evidence/memory-a1/capture.json) is the authoritative A1 timing sample. The original acquisition command was `DOTNET_TieredCompilation=0 taskset -c 3 ./dfid memory calibrate protocols/memory-v1.json`. This command takes fresh measurements and requires a pinned Linux process. Repeating it on the opened sizes can only test reproducibility. Use the saved data in routine verification. Further predictive work needs a new protocol and fresh holdouts.

- Each kernel computes an integer sum along depth for every pixel. SoA reads a contiguous scalar field. AoS reads the first word of four contiguous integers per voxel with unused fields set to −1. These layouts model one field access. Neither measures full multivariate evolution.
- Column order reduces each pixel in a register, storing one result. Plane order zeros the image then streams each depth plane with a read and write per output update. Blocked order processes 64 consecutive image pixels at a time across all planes. Image poisoning before each timed batch checks for omitted writes. Summation covers every voxel with no floating-point tolerance. Poisoning pre-touches output lines. Batches share buffers and cache state with earlier traversals. Virtual second passes omit poisoning and predecessor effects.
- CPU and virtual execution use the same generic traversal with specialized buffers. The latter feeds line numbers to independent, non-inclusive, set-associative LRU caches with write allocation and writeback. Source and image begin on separate line boundaries in one synthetic address space. A dirty victim propagates a full line downward before a demand fill. Writeback visits incur lookup cost without a read miss. Dirty lines still resident at the end remain cached. RAM bytes equal line size times the sum of L3 demand misses and L3 dirty evictions.
- Line index modulo set count or bank count selects the resource. RAM row index is integer line index divided by bank count and then by lines per row. A conflict is a change from a previously opened row on the same bank. Optional NUMA nodes interleave 4 KiB pages by page index modulo node count. All accesses originate at node zero, with independent open rows per bank per node.
- Modeled time adds lookup cost per level visit, RAM cost per line, conflict penalties and optional remote penalties. A hypothetical barrier costs `sync_ns` between consecutive columns, planes or blocks according to traversal. The default assumes zero synchronization and one node. This serial sum excludes arithmetic, prefetching, overlap, TLB activity, coherence and operating system effects. No hardware counters were read. The simulated times have no physical calibration.
- Matrix summaries use a thread-safe in-process cache keyed by side for the default profile only. Sides range from 2 to 128. Each cache level has at most 32768 sets and 16 ways. No trace event list is materialized. Each call to inspect creates a fresh model.

## A1 record, 2026-12-12

Preregistered at 4dd302a. Built d4dd2d4 with SDK 10.0.405, runtime 10.0.16, Linux, Intel i7-11800H, logical CPU 3, powersave governor. The [capture](../sim/evidence/memory-a1/capture.json) includes binary and protocol hashes, 2952 samples and output sums. The measurement phase including setup and fitting took 2921.3 ms of wall time and 2920.9 ms of process CPU time. Peak resident memory was 185298944 bytes. One pinned execution does not control background activity or frequency changes. No outliers were discarded.

**The overall calibration screen failed.** The AoS column model missed all three held-out limits. No ordering reversal was detected. Values below give median absolute percentage error for interpolation followed by the baseline in parentheses.

| Representation | Order | 40 | 72 | 104 | Screen |
|---|---|---|---|---|---|
| SoA | Column | 5.78 (5.79) | 7.57 (5.87) | 10.08 (6.80) | Pass |
| SoA | Plane | 4.26 (5.36) | 2.38 (6.56) | 4.06 (4.80) | Pass |
| SoA | Blocked | 6.10 (5.97) | 4.93 (6.32) | 10.90 (5.33) | Pass |
| AoS | Column | 39.63 (37.57) | 31.63 (2.23) | 24.26 (3.44) | Fail |
| AoS | Plane | 4.70 (5.26) | 3.37 (5.47) | 16.03 (14.51) | Pass |
| AoS | Blocked | 7.26 (6.54) | 5.99 (4.69) | 15.69 (22.70) | Pass |

### Investigating the M06 training residuals

The [synthetic cache record](../sim/evidence/memory-a1/cache.json) stores cold and second-pass counts. The table pairs those second-pass counts with independent measured medians. These quantities have different units.

| Side | SoA column ns per voxel | SoA plane ns per voxel | Virtual column L1 misses | Virtual column L2 misses | Virtual RAM transfers |
|---|---|---|---|---|---|
| 16 | 0.552 | 0.591 | 0 | 0 | 0 |
| 20 | 0.555 | 0.578 | 117 | 0 | 0 |
| 124 | 0.997 | 0.573 | 120125 | 120125 | 0 |
| 128 | 2.580 | 0.575 | 2113536 | 2113536 | 262144 |

At side 16 the SoA source and image total 17408 bytes and fit this modeled L1. The two small measurements differ little. These controls do not establish that cache conflicts caused the original 16-side residual. The larger stride at 128 is 65536 bytes, or 1024 lines. All depth accesses for a given column map to one set in the modeled L1 and L2. At 124 the stride is 961 lines. The measured column time rises sharply at 128 while contiguous plane time remains similar. This association warrants testing padded strides and measuring actual cache and TLB events under a new protocol. A1 uses dense inputs and a layout-aware loop. It does not replace the original M06 capture or qualify an accelerator.
