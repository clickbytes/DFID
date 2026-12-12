# B4 host projection timing

## Preregistered question

Does a tile width chosen from a 64 KiB working budget consistently reduce the elapsed time of a sequential float64 projection on this CPU? The [frozen protocol](../sim/protocols/host-tiling-v1.json) tests one loop and one host. The budget determines only a traversal width. It does not impose a physical limit on host memory. No link, near-memory, occupancy or other modeled delay enters the timing. A measured CPU result cannot validate the [B2 virtual schedule](TILING.md).

## Design

1. Use .NET 10 Release on Linux, in one process pinned to one logical CPU. Disable tiered compilation. Report the core, CPU model, power governor where available, runtime, binary digests, timer frequency, protocol bytes digest, process peak resident memory, managed allocations and elapsed wall and process CPU time across the experiment. Keep these totals separate from the individual kernel samples.
2. Visit N = 64 (negative control), 88, 160, 192, 224 (primary), 128 and 256 (diagnostic), in that order. At each N compare K = 1 then 4 equal-depth means, reusing a dense scalar array. Fill all N³ doubles using 1 minus successive System.Random(73019) uniform fractions, restarting at each size. Preallocate an output of K N² doubles. Compare each invocation bit for bit against a separately computed scalar oracle that reduces complete sightlines in ascending depth order.
3. For each size and K, compare full rows (width N), the largest fitting width W under the B2 rule with 256-byte blocks and 32-byte descriptors, and max(1, floor(W / 2)). At 64 the full and fitted widths coincide. Retain both as separately timed labels. For each invocation traverse rows, contiguous x chunks, slabs, ascending depth and then x. Clear output accumulators inside the kernel and divide each completed sum by N/K. Handle the last partial chunk. Keep width selection, validation, input setup, output poisoning, randomization and reporting outside the clock.
4. Warm up each label eight times. Run 41 paired rounds, one invocation per label per round. Shuffle the three labels in place before each round with an independent System.Random(58913 + 10 N + K) stream starting in full, fit, half order. Record the order and raw ticks for every round. Use Stopwatch timestamps. Keep all samples including interruptions. A parity failure or invalid timer result terminates the experiment. The development check uses only 16 and 32 with full and partial row widths.
5. For each nonreference label compute the median across rounds of 1 − time(label) / time(full). For a descriptive 95% interval, resample 41 whole paired rounds with replacement 2000 times using System.Random(270733), restarting identically across labels and conditions. Take each replicate median, then linearly interpolate sorted medians at 0.025 and 0.975 times 1999. Sequential repeats can be correlated. Intervals describe within-run variation only.
6. Require the absolute median shift of the duplicated fitted width at side 64 to be at most 5% for both K. The primary screen additionally requires the fitted width to achieve median reduction at least 5% and lower percentile strictly above zero in **every** primary size and K. All checks must pass. Report all failures. The half-width variant and sizes 128 and 256 remain exploratory, irrespective of outcome. Do not select a winning width retrospectively or infer a hardware ranking. A follow-up changing the selector or decision rule needs a new protocol and fresh test sizes.

## Interface and reproducibility

Use `./dfid experiment host-tiling-check` from the sim directory for the development controls. It returns twelve SHA-256 digests of the little-endian binary64 output arrays in slab-major order. The Python check independently builds these small arrays and verifies the digests. It never schedules a timing study.

The collection command below requires a Release build and an available logical CPU, shown as 3. It takes fresh measurements and writes the result to stdout. Use a new output file. Once the planned sides have been observed, reuse the archived capture for checks. Repeating the same workload does not reserve a new test set.

```sh
mkdir -p runs
DOTNET_TieredCompilation=0 taskset -c 3 ./dfid experiment host-tiling protocols/host-tiling-v1.json > runs/host-tiling.json
python3 -B tests/host_tiling.py runs/host-tiling.json
```

The `samples` array has 41 entries per condition. In each, `order` is the order of the three label indices during that round. The `ticks` array is always indexed by label, with full = 0, fit = 1 and half = 2. Divide by the reported timer frequency to obtain seconds. A gain of 0.05 denotes 5% lower time than the full row. The `passed` field is null for diagnostic sizes. The aggregate `results.passed` requires both control and primary checks. The `phase` totals include data setup, oracle checks, warmups and statistical analysis. Peak resident memory is process-wide. The output hash is of the final validated image for each condition. All warmup and timed images are checked outside their individual clocks.

This traversal is a standalone workload. Inputs are prefilled, outputs are reused and poisoned between invocations, and no attempt is made to flush caches. The study does not observe an actual 64 KiB bank, memory bandwidth, transfer costs or a device controller. Scheduling interference, clock changes and thermal effects can change elapsed time on the same host. Preserve failures, particularly any shift in the identical-width controls.

## B4 capture 01

**The fitted width failed all eight primary comparisons.** The two identical-width controls passed. Every primary fitted median was slower than the full row and every upper interval endpoint fell below zero. The primary slowdown ranged from 1.0332% to 34.9680%. The smaller widths also failed to reduce median elapsed time. The diagnostic slowdowns above 100% at side 256 mean the timed kernels took more than twice as long as full rows in the median paired ratio.

The [archived capture](../sim/evidence/host-tiling-v1/capture.json) has SHA-256 `4770c2775eb1b3681018f27ce18953b883e2c8880b25ea37df5e3d51c855135d`. The command above used logical CPU 3 and protocol SHA-256 `bcbffdb5649f350feb2bea7bf0c4f1d6c221d54bb0a36e40bfe15381409e77b3`. The host ran Linux x86-64 on an Intel Core i7-11800H with the powersave governor. The recorded Release build was `1.0.0+e9d29678a6798b10f4856eecdad07bc680445bd6` on .NET 10.0.16 with tiering disabled. At 1,000,000,000 timer ticks/s the phase took 23,040.1968 ms elapsed and 23,034.733 ms of process CPU time, with 355,010,552 managed bytes allocated and peak resident memory of 390,160,384 bytes.

Each shift is the median paired time reduction in percentage points of full-row time, followed by its descriptive 95% bootstrap interval. Entries are rounded to four decimal places. The capture retains the original ticks and unrounded values.

| Role | N | K | Full median (ns) | Fit width | Fit reduction (%) | Half width | Half reduction (%) |
|---|---:|---:|---:|---:|---:|---:|---:|
| control | 64 | 1 | 234369 | 64 | +0.0204 [-0.0473, +0.1122] | 32 | -11.1035 [-11.2783, -11.0490] |
| control | 64 | 4 | 261854 | 64 | -0.1761 [-0.5828, +0.1307] | 32 | -10.5611 [-10.8280, -10.2674] |
| primary | 88 | 1 | 609351 | 81 | -1.0567 [-1.2130, -0.0365] | 40 | -5.4628 [-5.5443, -4.4253] |
| primary | 88 | 4 | 633133 | 78 | -1.0332 [-2.3626, -0.8320] | 39 | -5.8976 [-6.0514, -4.7989] |
| primary | 160 | 1 | 4494894 | 45 | -22.6221 [-24.0677, -20.3684] | 22 | -59.8131 [-64.1962, -56.7771] |
| primary | 160 | 4 | 5107208 | 44 | -11.8516 [-13.9464, -10.1619] | 22 | -31.4761 [-35.6750, -29.9015] |
| primary | 192 | 1 | 8719658 | 37 | -26.9488 [-27.9368, -25.3195] | 18 | -2.5794 [-3.2133, -1.9831] |
| primary | 192 | 4 | 8838015 | 37 | -20.7727 [-23.4668, -19.9669] | 18 | -2.6331 [-3.9800, -0.4394] |
| primary | 224 | 1 | 12085648 | 32 | -34.9680 [-36.3600, -34.1313] | 16 | -15.1735 [-15.5416, -13.5282] |
| primary | 224 | 4 | 12360359 | 31 | -31.2629 [-32.2984, -29.9793] | 15 | -15.2976 [-16.9912, -14.8310] |
| diagnostic | 128 | 1 | 1807847 | 56 | -7.0131 [-9.4306, -0.9838] | 28 | -17.1219 [-19.6660, -9.2515] |
| diagnostic | 128 | 4 | 1854572 | 55 | -12.9422 [-14.2841, -11.3457] | 27 | -23.1263 [-28.4252, -21.9527] |
| diagnostic | 256 | 1 | 19905638 | 28 | -137.6979 [-142.6276, -136.5327] | 14 | -169.5872 [-172.1671, -165.5502] |
| diagnostic | 256 | 4 | 20916058 | 27 | -133.9789 [-136.9337, -132.4853] | 13 | -188.6174 [-190.1427, -186.0152] |

Run `python3 -B tests/host_tiling.py evidence/host-tiling-v1/capture.json` from `sim` for the offline audit. It reproduced the label order in all 574 paired rounds, all widths, median times, paired reductions, percentile intervals and decisions. All twelve development digests matched, the modified-protocol test rejected the change and the timing run completed without a parity failure. The failed screen concerns elapsed time alone. There are no hardware counters here to distinguish additional loop overhead from locality, prefetch or other host effects. The measurements cover one process and scheduler context on a single host.
