# B7 host projection traversal

## Preregistered question

In [B4](HOST-TILING.md) narrower pieces of a row slowed down the dense CPU kernel. Does reading the input plane by plane instead reduce elapsed time consistently relative to the full-row traversal? This [protocol](../sim/protocols/host-locality-v1.json) compares measured time directly. No placement cost, simulated cache, bank budget or device rate participates.

## Work and controls

Measure a single sequential Release .NET 10 process pinned to one logical CPU on little-endian Linux, with tiered compilation disabled. Use fresh primary side lengths N = 108, 148, 188 and 228, then revisit 128 and 256 as diagnostics. Visit K = 1 then 4 equal-depth slabs at each N. Each input is an N³ array of binary64 values filled in z, y, x order with 1 minus successive System.Random(83021) uniform fractions, restarting at every N. Reuse this input and one K N² output buffer per condition. Poison output with NaNs before each invocation. Require every output bit to match an independent scalar reference summing each pixel in ascending depth order, then dividing by N/K.

All four labels read full rows. Each clears its output accumulators and divides by the depth within the timed kernel.

| Index | Label | Order from outer to inner |
|---:|---|---|
| 0 | row | B4 full row, y then slab then z then x |
| 1 | duplicate | Identical call and width as row, negative control |
| 2 | plane | slab then z then y then x |
| 3 | block | slab then bands of eight rows then z then y then x, clipping the last band |

The plane and block labels share a band kernel with heights N and 8 respectively. Each clears and divides a whole band at a time. Every primary N leaves four rows in the last short block. The comparison includes differences in loop and clearing costs. A timing difference alone cannot establish its cause.

## Collection and decision

Warm up each label eight times in index order. Take 41 rounds of four invocations. Shuffle [0,1,2,3] in place before each round with System.Random(68917 + 10 N + K), preserving the previous permutation. Store the order and raw Stopwatch ticks indexed by label. Measure only each traversal call, with setup, selection, randomization, poisoning, validation and reporting outside the clock. Keep all samples. Abort on any parity failure, invalid timing or environment check.

Report each median time and the median paired reduction 1 − time(label) / time(row) per condition. Resample 41 paired rounds with replacement 2000 times, restarting System.Random(370739) for every comparison. Interpolate the sorted medians linearly at 0.025 and 0.975 times 1999. These descriptive 95% intervals capture variation within one run. Serial correlation, processor frequency and scheduling may affect results.

Require the absolute median duplicate shift to be at most 5% in **every** condition, including diagnostics. Require plane median reduction at least 5% and lower endpoint strictly positive in **all eight** primary comparisons. Both requirements must pass. Report each failure. Block results and plane comparisons for 128 and 256 remain exploratory and cannot rescue a failed decision. These timings apply to this CPU workload only and do not rank hardware.

## Reproduction

From `sim`, use `./dfid experiment host-locality-check` for untimed development checks at sides 12 and 20 with both K and all four labels. Both sizes exercise the partial band. A reserved measurement on logical core 3 would use the following commands after building Release.

```sh
mkdir -p runs
DOTNET_TieredCompilation=0 taskset -c 3 ./dfid experiment host-locality protocols/host-locality-v1.json > runs/host-locality.json
python3 -B tests/host_locality.py runs/host-locality.json
```

The Python audit replays the schedule and bootstrap from the capture. Use the archive after collection. Retesting observed sizes cannot create a fresh primary set.
