# B8 · Paired process memory screen

## Plan before capture

The [frozen protocol](../sim/protocols/plane-memory-v1.json) compares one compact inference candidate against the B5 implementation at a36377a. The candidate fixed before capture is `c5c3c116ee6ce57745efdb833467b3dba7021935`. Both builds use SDK 10.0.405. Use two clean .NET Release builds, one Linux little-endian host and the same runtime and environment. Leave GC settings and resource limits unchanged. Each process runs all six [B5 scenes](PLANE-STUDY.md) in order at 256³ with both geometries and both estimators. Only the seed changes in the [workload](../sim/protocols/planes-v1.json).

Run five pairs sequentially in ascending seed order (67000–67004), baseline first on even seeds and candidate first on odd seeds. Launch each arm once in a new scratch directory with the same configuration bytes for both arms. No warmup, exclusions or retries. Abort on command failure, invalid output, failed B5 validation or changing build identity. Keep a negative comparison as a valid result.

On Linux, collect the child's maximum resident set from `wait4` in KiB and multiply by 1024. The launch script replaces itself with the .NET process. The maximum spans startup, scene evaluation, export and shutdown, including runtime and shared resident pages. Keep the CLI's earlier process peak through scene evaluation and maximum per-scene managed projection allocation separate. The candidate also reports maximum managed allocation during inference. The baseline has no corresponding counter. Managed allocation counts total bytes allocated on the calling thread during projection. It does not measure live heap size. Report elapsed monotonic time around each whole command for context only.

Require byte-identical `scores.json` and `validation.json` within each pair and at least 25% less external peak RSS in **every** pair. Compare integer byte counts before rounding. A failure on any seed fails the screen even if the median improves. This small host-specific test cannot establish a portable memory bound, physical hardware ranking, timing improvement or scientific validity.

## Capture and review

From `sim`, supply paths to both built `dfid` launchers. Redirect stdout once to a new file. Audit reads only the archive and the two protocols.

```sh
python3 -B tests/plane_memory.py capture /path/to/baseline/sim/dfid ./dfid > memory.json
python3 -B tests/plane_memory.py audit memory.json
python3 -B tests/plane_memory.py development ./dfid
```

Development uses the same binary on both sides at 16³ with seeds 700–704. Expect exact parity and a failed reduction target. CI uses only the saved audit. The compact record stores command order, seed-specific configuration hashes, paired digests, measured values and build provenance. Checksums detect accidental corruption. Reviewing digests cannot reconstruct the raw arrays or independently remeasure peak RSS.

## Recorded result

**All five pairs passed.** The compact scorer reduced external peak RSS by 60.56–60.75% on this Linux x86-64 host with .NET 10.0.16. Both builds produced byte-identical `scores.json` and `validation.json` within every pair. Each command ran `dfid experiment planes config.json study` once for all six scenes.

| Seed | First | Baseline RSS (MiB) | Compact RSS (MiB) | Reduction | Baseline (s) | Compact (s) |
|---|---|---:|---:|---:|---:|---:|
| 67000 | Baseline | 266.83 | 104.74 | 60.75% | 3.534 | 3.377 |
| 67001 | Compact | 266.57 | 104.98 | 60.62% | 3.443 | 3.333 |
| 67002 | Baseline | 266.38 | 104.92 | 60.61% | 3.677 | 3.374 |
| 67003 | Compact | 266.82 | 104.89 | 60.69% | 3.429 | 3.337 |
| 67004 | Baseline | 266.44 | 105.07 | 60.56% | 3.544 | 3.352 |

The CLI's earlier process peak equaled the external count for all ten commands. The maximum managed allocation for projection was 5,244,272 bytes per scene for both builds. Compact inference allocated up to 13,110,992 bytes per scene including observations, hashes, posterior estimates and mean scoring. The table shows elapsed time from process launch through exit, including export. Timing had no role in the decision.

The [saved capture](../sim/evidence/plane-memory-v1/capture.json) includes individual output digests and binary identities. Its file SHA-256 is `2414697ed653f45d8867ab9363ec6a406dbbe9c9e0268d25d701f8ed93139378`. To review it from `sim`, run the following command.

```sh
python3 -B tests/plane_memory.py audit evidence/plane-memory-v1/capture.json
```
