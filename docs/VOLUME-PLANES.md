# B5 synthetic volumes by plane

The [plane API](../sim/src/Simulation/VolumePlanes.cs) prepares the six [volume scenes](VOLUME.md) for random access to emission-time density. The original dense calls still accept sides 16, 32, 64 and 128. Only the plane API and the [projected-mean readout](../sim/src/Simulation/VolumeGenerator.cs) also accept 256. At that size one double plane occupies 512 KiB, compared with 128 MiB for a dense scalar cube. These figures count the numeric payload only.

## Contract

- Call `VolumePlanes.Create(scenario, side, seed, distanceLy, receptionYear)` once per scene and epoch. The same geometry, time conventions and seed streams apply as in the dense API.
- Call `Fill(z, destination)` with a span of exactly N² doubles. It overwrites all cells in y,x order, including any old contents. Depth zero is nearest. Plane order can be arbitrary. The generator has no mutable random state after construction. Concurrent consumers need separate destination buffers.
- To reproduce the dense projection, accumulate each noiseless sightline in ascending z order within its slab, then divide by the number of depth samples once. Separate partial sums or regrouping four averages into a column can change floating-point rounding.
- Pass `VolumeGenerator.ReadMeans(means, side, slabs, seed, noise, missingFraction)` an array of KN² finite values in [0,1] in slab,y,x order, with K equal to 1 or 4. The array remains unchanged. This method applies the same Gaussian noise and independent missing-data mask as `Observe`. Use the same observation seed for paired methods at a fixed geometry. A missing measurement remains null.
- Only measurement artifacts belong in blind estimation. Keep scene parameters, seeds, prepared profiles, noiseless means and density planes with the observation generator or evaluator.

The generator retains at most four full N² profile arrays for the two-filament case. Static clouds use three one-dimensional profiles each. A moving cloud has a separate x profile at each depth and uses that plane's emission epoch. No generated plane is cached. Storage for the generator is O(N²) or smaller. Producing all N planes takes O(N³) arithmetic. Evaluation can regenerate truth planes in a second pass instead of retaining a cube. Measurements, estimators, evaluator buffers and process overhead require separate accounting.

## Independent regression record

Run the [checks](../sim/tests/Planes/Checks.cs) from `sim`. The default path checks historical numeric values, exact masks and bitwise agreement on the current host. The optional second command adds the original byte comparisons.

```sh
dotnet run --project tests/Planes -c Release
dotnet run --project tests/Planes -c Release -- --strict-hashes
```

Both modes cover the four dense sizes and all six scenes at reception year 0, plus moving clouds at year 1000. Each case uses the ten development seeds 700–709 at D = 1000 ly. Observations use the corresponding seed, K = 1 then 4, noise SD 0.05 and missing fraction 0.2. These controls reuse no evaluation seeds.

### Portable checks

The [numeric fixture](../sim/tests/Planes/dense-numeric-v1.txt) was generated from the original dense implementation at commit `5d8b8bf`. The [reference script](../sim/tests/Planes/historical.py) retrieves VolumeGenerator.cs and VolumeStream.cs from Git, verifies their SHA-256 digests and compiles them in a temporary project with the [summary routines](../sim/tests/Planes/NumericReference.cs). It uses the original Observe method once without noise or masking to recover means, then again with the prescribed noise and masking. To inspect the comparison data from a checkout containing that commit, run `python3 tests/Planes/historical.py > /tmp/dfid-planes-comparison.txt`. Routine verification uses checked-in fixtures and needs no Git history.

Each of the 280 records gives N, scene, year and seed, followed by seven density statistics. For each K the next fields are a mask digest, seven observed-value statistics and the first four visible residuals after subtracting their clean means. SHA-256 of one byte per sample (present = 1, missing = 0) checks every mask exactly. The numeric checks allow absolute error up to `2e-14 + 2e-13 × |reference|`. This leaves a small allowance for different math-library rounding on unit-scale values.

The seven statistics are the mean, mean square, maximum, three means weighted by zero-based x, y and z indices divided by their axis lengths, and a mean weighted by a deterministic index mix. The z axis for observations indexes slabs. The mixed weight uses the top 16 bits of the low 32 bits of `index × 2654435761`, divided by 65536. Missing entries are omitted without renumbering. These summaries can miss localized differences. All 280 fields and 560 observation arrays additionally undergo exhaustive same-host binary64 comparisons between the current dense and sequential plane paths, including null positions. Those paths share generator code, so the historical reference supplies a separate check.

### Strict replay

The [original byte fixture](../sim/tests/Planes/dense-v1.sha256) was produced with .NET 10.0.16 on Linux x64. Each of its 28 records gives N, scene, reception year, field digest and measurement digest. Concatenate dense outputs for seeds 700–709 in increasing order and hash little-endian binary64 values in original array order with SHA-256. For measurements concatenate K = 1 then K = 4 within each seed. Encode null as negative infinity only in the checksum stream.

Bitwise historical replay depends on native math functions and CPU dispatch. On the reference host both modes passed. With `GLIBC_TUNABLES=glibc.cpu.hwcaps=-AVX2,-FMA,-AVX` the portable checks passed while strict replay detected a field digest change for the 16³ Gaussian cloud. Investigate differences before revising either fixture. An isolated corruption of the first numeric value failed the fixture digest guard and still failed the numeric comparison after updating only the test copy of that digest.

Both modes also check out-of-order and concurrent plane fills, invalid inputs and the dense size limit, and sample side 256 without creating a dense cube. A thread-local allocation guard covers construction and selected fills after warmup. It does not measure complete workflow memory.
