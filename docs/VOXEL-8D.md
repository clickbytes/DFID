# Physical samples — 8D+F
![Voxel contract](../assets/02-voxel.svg)

DFID adapts [FRACTALS 8D+F](https://github.com/clickbytes/FRACTALS/blob/main/docs/STATE_8D.md), whose eight entries are typed domains, possibly arrays, tensors, distributions or graphs. They are **not eight physical coordinate dimensions**. BABE supplies multiscale population evolution; its implemented state.py uses hot/warm/cold arrays and sparse composition, not a complete physical universe decoder. MATTER supplies relational context, units, provenance and explicit unknowns. This is a new presentation mapping, not a change to any upstream schema.

| ID | Domain | Examples | What a telescope actually constrains |
|---|---|---|---|
| G | Geometry | local Cartesian support, metric, frame, solid angle, physical size, distance | angular position; physical depth needs independent distance/geometry |
| C | Causality | emission/arrival intervals, light cone, causal dependencies | arrival time measured; emission epoch conditional on distance and model |
| Q | Quantum | electronic/nuclear levels, spin, population distributions | selected transitions or population proxies; no full remote quantum state |
| P | Energy/momentum | mass, velocity, dispersion, internal energy, stress | Doppler component and radiative proxies; transverse components often unknown |
| M | Composition | species, elements, isotopes, charge state, abundances | line ratios/columns under model assumptions; not exact counts of nuclei |
| I | Interactions | effective law, opacity, EM fields, coupling IDs | polarization, splitting, transfer constraints where available |
| T | Thermodynamics | density, pressure, temperature, entropy, phase | model-dependent diagnostic ratios and continua |
| K | Kinetics/history | reaction rates, event lineage, age, residence time | repeated observations or population models; history is non-unique |
| F | Hierarchy | parent/child IDs, scale, support, error and correlation | adaptive resolution under justified information and compute budget |

Per **field** store value or distribution, units, frame, epoch, support, status, evidence IDs, method and uncertainty/covariance reference. Status uses FRACTALS terminology: KNOWN (directly recorded or otherwise justified at declared precision), ESTIMATED, UNKNOWN, NOT_APPLICABLE, CONTRADICTORY. In addition attach an evidence class: observed, calibrated, interpolated, prior-conditioned, simulated, forecast. A calibrated native spaxel is not a measured physical voxel. No label substitutes for uncertainty. Record effective spatial resolution independently of voxel cell size.

## Separate spaces
- Raw detector: native pixels/frames or events (detector coordinate, timestamp, channel, counts/ADU, calibration ID).
- Observation cube: sky coordinates, wavelength, observing time, optional polarization. Preserve sampling and covariance. Wavelength is not line-of-sight position.
- Physical reconstruction: adaptive spatial supports with G,C,Q,P,M,I,T,K and F.
- Prediction: model evolution to another epoch with initial-state and model uncertainty; never mixed into observation.
- Provenance graph: immutable hashes and links from observations to algorithms, priors, inferred parameters and exports.

Conceptual field V(r,t) = {G,C,Q,P,M,I,T,K; F}. Each block can have different resolution and uncertainty. Store dense spectra only when needed; cold data and shared reference models remain separate.

## Interpolation is a family of operations
1. Detector/angular: fit native coordinates, masks, calibrated PSF/LSF; compare nearest, linear and physically constrained interpolation. Propagate correlation introduced by resampling.
2. Spectral: line profile and instrumental response fitting; do not sharpen beyond information supported by likelihood.
3. Physical depth: infer via multiple independent distance-tagged tracers (e.g. parallax/extinction/velocity); integrate along rays and test competing 3D configurations. Velocity is not distance in general.
4. Across physical states: interpolate only within a valid regime/model, preserving positivity, charge, composition basis and appropriate conservation. Do not average isotope identities, categorical states or provenance as numbers.
5. Temporal: use retarded emission times and stated evolution model; interpolation between epochs is not extrapolation to the present. A radioactive parent population obeys N(t)=N0 exp(-lambda t) only for the specified decay process and conditions. Stable material is not assigned a universal half-life.
6. Across scales: use sparse octree / blocks / mesh, aggregate conserved extensive quantities once; refine only if expected observable improvement, resolution and uncertainties support it. Prevent double counting of parent and child.

Mathematical sketch: given observed y, calibrated operator H and latent state s, p(s|y) ∝ p(y|H(s), calibration) p(s|model). Independent measurements can narrow a posterior; the prior cannot manufacture evidence. Use held-out prediction and coverage, compare classical baselines, and show alternate solutions in null directions. The [PRISM mathematical contract](https://github.com/clickbytes/PRISM/blob/main/docs/MATHEMATICS.md) gives scaled Jacobian/SVD/Fisher checks. Render unknown and ambiguous regions explicitly.

## Example
[voxel.json](../examples/voxel.json) is a fictional local-cloud posterior sample, with no external data, no actual astronomical discovery and no asserted real instrument. It illustrates how a missing pressure and isotope abundance remain null.

## v0.2 time-indexed profile
![Time-indexed sample](../assets/10-voxel-anatomy.svg)
Distinguish RAW, OBS, LC, REF, HIST, FORE, FP products. Per field attach status separately from evidence class; record support, effective resolution, frame, units, source, calibration/model IDs, covariance and transformation lineage. Record reception and emission-time distribution separately, chosen reference epoch, proper-time interval and meaningful formation epoch; forecast horizon can be unknown. Time coordinate, temporal sampling and material proper time differ. Dynamic voxel lineage tracks flux and population IDs; a spatial cell is not a persistent material parcel. Interpolating a value inside observed support is not the same as extrapolating its evolution. See [temporal contract](TEMPORAL-RECONSTRUCTION.md). No change to upstream FRACTALS ABI or domain labels.
