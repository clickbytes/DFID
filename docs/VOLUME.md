# Synthetic volume controls

The [scene generator](../sim/src/Simulation/VolumeGenerator.cs) provides six analytic test fields for blind reconstruction experiments. Each field describes a dimensionless density in the interval [0,1] inside a fictional 1 ly cube. These fixtures have no assigned chemical abundance or physical mass. They are separate from the SOL-500 reference. They do not model radiative transfer, stellar dynamics or an actual detector.

## Sampling geometry

Use `VolumeGenerator.Generate(scenario, side, seed, distanceLy, receptionYear)` with side N equal to 16, 32, 64 or 128. Array order is `(z * N + y) * N + x`. Index i on any axis denotes coordinate `(i + 0.5) / N − 0.5` ly. Increasing z runs away from the observer. Centre distance D must exceed 0.5 ly. The input and derived epochs must be finite.

Parallel rays in the flat, aligned approximation give emission year `receptionYear − D − zOffset` when c is 1 ly/year. At D = 1000 ly, reception year 0 and N = 32, the first and last voxel centres have epochs −999.515625 and −1000.484375 years. The 0.96875-year spread differs from the one-year spread between physical faces. Off-axis path differences are ignored. Use this approximation for illustrative distant scenes. See the [time contract](TEMPORAL-RECONSTRUCTION.md).

## Six scenarios

| Identifier | Construction |
|---|---|
| `uniform` | Spatially constant random level in [0.25, 0.75) |
| `gaussian-cloud` | Single isotropic Gaussian with seeded centre, peak 0.7–1 and width 0.10–0.15 ly |
| `filaments` | Two curved ribbons along y, each with peak weight 0.5, width 0.055 ly and an independent seeded phase |
| `overlapping-clouds` | Two clouds offset by 0.08 ly along x, centred on opposite sides in z with weights 0.52 and 0.48 |
| `moving-cloud` | A Gaussian translating along x at 0.0001 ly/year. At local emission year t its centre is x₀ + 0.0001 × (t + 1000) ly |
| `multi-component` | Background 0.05, diffuse Gaussian of weight 0.25, compact Gaussian of weight 0.40 and a filament of weight 0.30 |

Widths are standard deviations. The seed fixes shape parameters independently of resolution and epoch. Only the moving cloud changes with time. For a fixed depth a 1000-year increment shifts its centre by 0.1 ly. Different z slices sample slightly different positions. The field represents the past light cone. A translated cloud may leave the finite cube.

Peak weights bound the sum without rescaling each image. The discrete integrated density proxy is `sum(density) / N³` in the unit cube. Boundaries truncate the profiles. The proxy may change with motion or resolution. For component checks, `VolumeGenerator.Components(side, seed)` returns four separate truth arrays for the static multi-component case. Add Background, DiffuseCloud, CompactCloud and Filament in that order. Their noiseless projected sums match the projected total. The same summed measurements admit many alternative decompositions.

## Measurements and isolation

`VolumeGenerator.Observe(density, side, slabs, seed, noise, missingFraction)` averages each sightline over one or four contiguous equal depth slabs. Output index is `(slab * N + y) * N + x`. With four slabs, the mean of the four noiseless samples recovers the full-column mean. Four slabs assume extra idealized depth constraints. A single projected image alone cannot supply them.

Noise is independent additive Gaussian error with absolute standard deviation `noise` in density units. The supported range is zero to one sixteenth of the largest finite double to prevent overflow. Values are unclipped, including negative values. A separate Bernoulli mask with probability `missingFraction` in [0,1] sets unavailable samples to null. A measured zero remains valid.

[Random streams](../sim/src/Simulation/VolumeStream.cs) derive the initial SplitMix64 state from the first eight SHA-256 digest bytes in little-endian order. The UTF-8 keys have the prefix `dfid-volume/1/` and these suffixes.

- `shape/{scenario}/{seed}` for continuous shape parameters
- `noise/{side}/{slabs}/{seed}` for Box–Muller draws
- `mask/{side}/{slabs}/{seed}` for missingness

At fixed observation seed and geometry, all scenarios and noise amplitudes share the same underlying standardized draws. Increased missingness removes more of the same pixels. Keep one measurement artifact for all methods in a paired comparison. Use distinct observation seeds for independent replications and group correlated outputs together during scoring. The scene seed and observation seed are independent caller choices.

Pass only the selected measurement array, geometry, units and declared uncertainty to inference. Keep scenario identifiers, random seeds, component fields, true density and other observation variants in separate evaluator storage. The library itself provides no filesystem isolation.

## Regression controls

Run from `sim` with the .NET 10 SDK.

```sh
dotnet run --project tests/volume/VolumeChecks.csproj -c Release
```

The [standalone checks](../sim/tests/volume/Checks.cs) cover all six scenarios, replay, signed seeds, shape bounds, integrated-density convergence at a fixed seed, slab ordering, component accounting, time-of-emission offsets and translation across two reception epochs. They test noisy and masked samples against moment bounds and missingness rates. The Gaussian centre is recovered from adjacent log densities independently of the generated centre parameter. The controls validate these synthetic operators only.
