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

## B7 capture 01

**The plane traversal passed the prespecified screen.** Across all eight primary comparisons, median paired time reductions ranged from 10.8109% to 41.1593%. The smallest primary lower endpoint was +9.9191%. All twelve duplicate controls passed, with absolute median shifts at most 1.7327%. In the 256, K = 4 diagnostic, the duplicate interval excluded zero. That small shift on an identical call illustrates within-run variation. The prespecified control threshold applies to the absolute median alone.

The [archived capture](../sim/evidence/host-locality-v1/capture.json) has SHA-256 `0bde20fea8d7750e75e19f98502699bc0df38058c0c1bd61eb74a8d6b01f8364`. Collection used the command above on logical CPU 3, with protocol SHA-256 `09a935dea9e6a3c17c7d2087cc9acf956d5d93773e4ab31b0d7bf5f850f4306d`. The host was an Intel Core i7-11800H running Linux x86-64 with the powersave governor. Release build `1.0.0+c166a78fa77244f35d4ba57aa71b1fc64c9e29a9` ran on .NET 10.0.16 with tiering disabled. The timer recorded 1,000,000,000 ticks per second. The whole phase, including setup, validation, warmups and analysis, used 18,815.7647 ms elapsed and 18,764.981 ms of process CPU time, allocating 351,998,024 managed bytes and reaching 385,241,088 peak resident bytes.

### Median kernel time in nanoseconds

| Role | N | K | Row | Duplicate | Plane | Block |
|---|---:|---:|---:|---:|---:|---:|
| primary | 108 | 1 | 1072070 | 1069481 | 958754 | 952001 |
| primary | 108 | 4 | 1126732 | 1115296 | 999021 | 993041 |
| primary | 148 | 1 | 4537028 | 4438340 | 2638305 | 2801588 |
| primary | 148 | 4 | 4816571 | 4839352 | 2761083 | 2936394 |
| primary | 188 | 1 | 9280672 | 9244627 | 5493407 | 5817742 |
| primary | 188 | 4 | 9177843 | 9138424 | 5584276 | 5786406 |
| primary | 228 | 1 | 14053999 | 14105906 | 9628843 | 10271219 |
| primary | 228 | 4 | 14416478 | 14492333 | 9747529 | 10086917 |
| diagnostic | 128 | 1 | 1798101 | 1806049 | 1623802 | 1626916 |
| diagnostic | 128 | 4 | 2066594 | 2091334 | 1723777 | 1714968 |
| diagnostic | 256 | 1 | 20786592 | 21070904 | 14043731 | 14602458 |
| diagnostic | 256 | 4 | 24908399 | 25228119 | 16223361 | 16466690 |

### Median paired reduction and descriptive 95% interval (%)

Positive values indicate shorter kernel time relative to the row in the same round. The median of paired reductions can differ from a ratio of the separate medians above. Values below are rounded to four decimal places.

| Role | N | K | Duplicate | Plane | Block |
|---|---:|---:|---:|---:|---:|
| primary | 108 | 1 | -0.2313 [-0.8502, +2.5315] | +10.8109 [+9.9191, +11.7790] | +11.0636 [+10.6339, +12.0564] |
| primary | 108 | 4 | +0.0367 [-0.6763, +1.3220] | +10.8762 [+10.4250, +13.1395] | +11.6419 [+10.8795, +13.4452] |
| primary | 148 | 1 | +1.7327 [-0.9677, +4.0670] | +39.9993 [+38.5118, +42.6865] | +36.6732 [+35.2662, +39.3086] |
| primary | 148 | 4 | -1.2210 [-3.3701, +1.0592] | +41.1593 [+39.6440, +42.1852] | +38.8575 [+37.4739, +40.2053] |
| primary | 188 | 1 | -0.4515 [-2.0265, +1.0189] | +40.2250 [+39.6968, +41.0999] | +36.8869 [+36.1829, +37.6452] |
| primary | 188 | 4 | -0.2095 [-1.7678, +1.7115] | +39.2724 [+38.3804, +39.6591] | +36.9064 [+36.3854, +38.2169] |
| primary | 228 | 1 | -0.2460 [-0.8672, +0.2374] | +32.0195 [+30.9253, +32.2968] | +26.5188 [+26.2901, +27.2161] |
| primary | 228 | 4 | -0.3679 [-1.1347, +0.2212] | +32.7665 [+31.8525, +33.1309] | +30.3425 [+29.9382, +30.9046] |
| diagnostic | 128 | 1 | +0.2644 [-2.2003, +3.4742] | +10.1805 [+9.1872, +12.7506] | +10.2990 [+7.6982, +15.7513] |
| diagnostic | 128 | 4 | -1.3699 [-7.0383, +1.3461] | +16.1662 [+14.8291, +17.0194] | +16.3883 [+11.1160, +17.2253] |
| diagnostic | 256 | 1 | -0.2121 [-1.0425, +0.6382] | +33.2412 [+32.3377, +34.3101] | +30.8959 [+30.1000, +31.9897] |
| diagnostic | 256 | 4 | -1.5816 [-3.0407, -0.3963] | +35.3772 [+33.7247, +36.0405] | +32.8880 [+30.1872, +33.9618] |

### Verification and limits

From `sim`, run `python3 -B tests/host_locality.py evidence/host-locality-v1/capture.json`. The independent audit matched the label order for all 492 paired rounds, all kernel medians, bootstrap intervals and decisions. All 16 development digests matched and the modified protocol was rejected. No parity failure occurred in collection.

Every arm has width N. The duplicate invokes the same full-row delegate as the reference. Only traversal and band height change in the alternatives. Compare labels **within this run**. B4 used a different input seed, label set and timing harness. Even shared diagnostic sizes do not support cross-run comparisons. The block results remain exploratory.

This kernel starts from a resident dense buffer and computes either K = 1 or K = 4 in isolation. The simulator’s [streaming plane projection](../sim/src/Simulation/PlaneProjection.cs) generates each plane, hashes it, validates density and accumulates both geometries together. B7 excludes those additional operations as well as observation generation and inference. It gives no end-to-end speedup estimate for the simulator, no evidence of a particular cache mechanism and no hardware ranking.
