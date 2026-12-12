# DFID — Deep Field Interpolation Device

**From light to layered matter.**

> A hypothetical observatory that collects calibrated light and reconstructs an evidence-linked, uncertainty-aware, multiscale representation of distant matter.

**Concept proposal v0.1 · 2026-12-12 · No instrument has been built.** DFID is a visual systems-design synthesis of the Clickbytes research portfolio, not another fundamental-physics programme, a claim of new physics, or a working telescope. All specifications are illustrative until measured. The 8D+F representation is eight typed domains plus a hierarchy, not eight physical spacetime dimensions.

![DFID conceptual observatory cutaway](assets/01-observatory.svg)

## A telescope that returns more than a photograph

A conventional integral-field spectrograph produces a cube of two angular coordinates and wavelength. DFID retains those native measurements and proposes an additional, separate inference product: a sparse physical region volume with posterior distributions for position, time, composition, energy, temperature, velocity and other observable-dependent properties. A spectral channel is **not** a physical depth slice. A voxel may be entirely unresolved; a missing field is not zero.

![From spaxels to physical voxels](assets/02-voxel.svg)

## System architecture

| Subsystem | Function | Upstream ownership |
|---|---|---|
| Optical head and detector | Segmented/monolithic aperture, wavefront control, IFU, tunable channels, timing, independent reference | [TRUTH](https://github.com/clickbytes/TRUTH), [SENSILICA](https://github.com/clickbytes/SENSILICA) |
| Observation contract | Preserve native counts, calibration covariance, masks, frames, clock and physical propagation | [ASAP](https://github.com/clickbytes/ASAP), [TRUTH](https://github.com/clickbytes/TRUTH) |
| Latent field | 8D+F typed regions, sparse hierarchy, history, uncertainty | [FRACTALS](https://github.com/clickbytes/FRACTALS), [BABE](https://github.com/clickbytes/BABE), [MATTER](https://github.com/clickbytes/MATTER) |
| Inverse model | Complementary tracers, depth inference, identifiability and observation design | [GERG](https://github.com/clickbytes/GERG), [PRISM](https://github.com/clickbytes/PRISM) |
| Active memory | Event-triggered bounded microcode near banks, immutable raw store | [NOVA-X PCA](https://github.com/clickbytes/NOVA-X/blob/main/research/pca/ACTIVE_MEMORY.md) |
| Classical compute | CPU control, GPU/CUDA reference solver, REL descriptors, architecture comparison | [NOVA](https://github.com/clickbytes/NOVA), [NOVA-X](https://github.com/clickbytes/NOVA-X), [MOSAIC](https://github.com/clickbytes/MOSAIC) |
| Quantum option | Small validated optimization/sampling experiments; separate optional optical quantum interferometry | External quantum-information literature; no Clickbytes quantum telescope implementation |
| Physical priors | Nuclear data, population evolution, domain-valid equations, explicit exclusions | [NICEIL](https://github.com/clickbytes/NICEIL), [SEED-G](https://github.com/clickbytes/SEED-G), [time-matters](https://github.com/clickbytes/time-matters) |

![System pipeline and evidence boundary](assets/03-pipeline.svg)

## Three configurations

- **DFID-C (classical reference):** existing optical/IR IFU data, conventional CPU/GPU, immutable storage. First demonstration is an offline replay, not an instrument build.
- **DFID-A (active memory):** same observation and numerical contract, near-bank execution for sparse local updates; compare against optimized classical incremental execution. No measured hardware speedup.
- **DFID-X (frontier concept):** DFID-A plus optional QPU and optional distributed optical quantum links. QPU failure must not block DFID-C/A. Quantum links, quantum memory and classical active memory are different systems. Not an FTL detector.

![Hybrid compute fabric](assets/04-compute.svg)

## Explore the proposal

| Document | Scope |
|---|---|
| [Concept and instrument architecture](docs/ARCHITECTURE.md) | Telescope, optical branches, deployment and performance envelope |
| [8D+F physical sample and interpolation](docs/VOXEL-8D.md) | Data contract, identifiability, spatial/spectral/temporal inference |
| [Distortion and evidence](docs/DISTORTION.md) | Forward model, distortion register and validation |
| [Hybrid compute and executable memory](docs/COMPUTE.md) | CPU/GPU/PIM/QPU, microcode, resource accounting |
| [Upstream map and evidence](docs/DEPENDENCIES.md) | Read-only references, roles and limitations |
| [Graph plan](docs/GRAPH-PLAN.md) | Staged concept development and exit conditions |
| [Illustrative observation](examples/voxel.json) | Explicitly synthetic sample; not an astronomical measurement |
| [SVG gallery](assets/README.md) | Original engineering concept diagrams |
| [Agent handoff](AGENTS.md) | Scope and anti-duplication rules |

![Cross-project knowledge graph](assets/05-portfolio.svg)

## Non-negotiable boundaries

1. Preserve raw counts; reconstructed values, simulations and actual measurements remain distinct.
2. Physical depth, past history and present-time state can be non-identifiable from one view. Report posterior ambiguity, not invented detail.
3. No faster-than-light signaling, no universal matter decoder, no guaranteed quantum advantage.
4. Distinguish correction of instrumentation from modeling genuine redshift, extinction, lensing and aging.
5. Own only the integration concept, interfaces and visuals here. Reuse upstream evidence with scope; never duplicate solvers or inflate their claims.

This repository deliberately has no compulsory submodule checkout or research boilerplate. See the upstream repositories for implementations, scientific records and their respective licenses.
