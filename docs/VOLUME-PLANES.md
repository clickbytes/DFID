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

Run from `sim` using `dotnet run --project tests/Planes -c Release`. The [checks](../sim/tests/Planes/Checks.cs) use a [frozen dense reference](../sim/tests/Planes/dense-v1.sha256) produced before this refactor at commit `5d8b8bf` with .NET 10.0.16 on Linux x64. The original VolumeGenerator.cs SHA-256 was `79be3db2e3b52153094e06237a7342122e39a4ba65e3de826ba62c56bf6b3c92`.

Each record gives N, scene, reception year, field digest and measurement digest. For each of the 28 records, concatenate original dense outputs for seeds 700–709 in increasing order with D = 1000 ly. All scenes use year 0. The moving cloud also has a year 1000 record. Hash little-endian binary64 values in original array order using SHA-256. For the measurement digest, concatenate K = 1 then K = 4 within each seed, using that seed for observations, noise SD 0.05 and missing fraction 0.2. Encode null as negative infinity only in the checksum stream. These are development controls, separate from the research evaluation sets.

The checks compare all 280 generated fields and 560 observations to their grouped fingerprints. They also compare one seed per record directly with the current dense implementation, exercise out-of-order and concurrent plane fills, enforce the dense size limit, check invalid input handling and sample side 256 without creating a dense cube. A thread-local allocation guard covers construction and selected fills after warmup. It does not measure complete workflow memory. Bitwise reproducibility assumes matching floating-point and math library behavior. Investigate platform differences before revising any fixture.
