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
