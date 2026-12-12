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
