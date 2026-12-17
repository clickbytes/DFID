# DFID — Deep Field Interpolation Device

**Light-cone reconstruction · Multidimensional matter-state evolution · Galactic fingerprint mapping**

*Observe the past. Reconstruct the present. Estimate the future.*

DFID is a conceptual computational observatory that combines calibrated astronomical measurements, time-indexed volumetric representations, physical evolution models and probabilistic inference. Its primary mission is to identify galactic environments with comparable structural, chemical, dynamical and evolutionary fingerprints, especially analogues of our Solar neighbourhood. A reference-epoch reconstruction of distant matter is a **model-conditioned forecast**, not an observation of the distant present.

[Roadmap](ROADMAP.md) · [Findings](FINDINGS.md) · [Research priorities](docs/NEXT-RESEARCH.md) · [Virtual instrument plan](docs/VIRTUAL-INSTRUMENT-PLAN.md)

**Concept v0.2 · 2026-12-12 · No DFID observatory has been built; no validated remote-present prediction system or new physical law is asserted.**

The [console simulator](sim/README.md) runs synthetic experiments up to 256³. The [0.4 preview results](docs/V04-RESULTS.md) cover resolution, observation cost, uncertainty and transfer across synthetic scenes. The [0.3.0 research report](docs/SPRINT-V03.md) covers observation costs, calibration, spatial uncertainty and measured CPU memory use. The original [feasibility report](sim/evidence/2026-12-12/REPORT.md) and [depth study](docs/SPRINT-V02.md) remain available. No hardware ranking or astronomical transfer is established.

**[Adaptive observation results](docs/ADAPTIVE-SUMMARY.md).** In the one-hour synthetic study, repeating a background measurement helped more than changing the final exposure in response to new data. The tested reinforcement learning policy trailed a one-step planner in 17 of 18 settings. [Inspect two sessions in the console](tools/AdaptivePilot/README.md#watch-one-session), [download the recorded counts](releases/adaptive-data-v1/README.md) or [replay the studies](tools/AdaptivePilot/README.md).

[Simulator releases](releases/README.md) · [Stable Linux x64 (0.3.0)](https://github.com/clickbytes/DFID/releases/download/sim-v0.3.0/DFID-0.3.0-linux-x64.tar.gz) · [Research report (PDF)](https://github.com/clickbytes/DFID/releases/download/sim-v0.3.0/DFID-0.3.0-report.pdf) · [Example results](releases/0.3.0/results/REPORT.md)

![DFID system: old light, calibrated observation, multidimensional reconstruction, evolution and environmental comparison](assets/07-dfid-hero.svg)

Explore the instrument in [DFID Studio](studio/README.md). Open an assembly, separate its components and follow a study to the simulator code, tests and archived results. The [coverage guide](studio/COVERAGE.md) lists which parts have supporting studies and which are design concepts.

[Research overview](docs/RESEARCH-MOCKUP.md) · [Science](#02--old-light-changing-matter) · [Reconstruction](#07--reconstruction-interpolation-retrodiction-and-forecast) · [Fingerprints](#10--galactic-spatiotemporal-fingerprints) · [Instrument](#11--the-observatory) · [All figures](assets/README.md)

## 01 — A computational observatory for evolving matter

DFID asks a particular question: **what can the light that has arrived tell us about the physical history and possible later state of a distant environment?** An exposure samples radiation, not every constituent of matter. A useful reconstruction must retain the observation's epoch, calibration and incomplete coverage, then combine independent tracers and physical constraints to estimate distributions of admissible states. Some properties can remain unknown, however powerful the computer.

The mission starts with a requested spatial volume, not necessarily a visible object. It aims to reconstruct the environment at the available emission epochs, estimate a state on a declared common time slice, and compare the resulting features with equivalent regions at matched scales. A secondary goal is to select the next observation that most improves the particular scientific question. DFID is therefore an instrument concept, a representation contract and an inference workflow, not a substitute for existing astronomy or a claim that the proposed combination is unprecedented.

Five cooperating layers define the architecture: observation (TRUTH, ASAP, SENSILICA); reconstruction (GERG, MATTER, PRISM); temporal evolution (FRACTALS, BABE, NICEIL); fingerprint mapping (GERG, ASAP, PRISM); and the computational fabric (NOVA-X, MOSAIC and optional quantum experiments). The first four define the science. The fifth provides resources for it. The entire proposal rests on standard causal physics; faster-than-light sensing is not a DFID objective.

## 02 — Old light, changing matter

An exposure is not a simultaneous inventory of an entire remote environment. For a nearby, approximately static configuration in a chosen frame, emission and reception times are related by

$$t_{\mathrm{em}}(\mathbf r)\simeq t_{\mathrm{obs}}-d(\mathbf r)/c.$$

For moving sources or curved spacetime use the appropriate retarded null path and specified spacetime model. For cosmological targets use the model-dependent lookback-time relation rather than substituting a generic distance divided by c. Redshift is not a unique geometric distance. A reference epoch is a coordinate-time convention, not an absolute universal present. Proper time along a material trajectory is distinct from coordinate time and is the appropriate local clock for decay and other specified processes.

Consider a fictional target: a cube with a side of one light-year, centered 1,000 light-years from the observer, with one axis directed along the line of sight. At reception t=0, in the static flat approximation the near and far face centers emitted their light at about −999.5 and −1000.5 years, respectively. Their emission epochs differ by one year. The centre is seen about a millennium in the past. The transverse angular width is approximately 1/1000 radian, or 3.44 arcminutes. This is the geometry of a requested reconstruction support, not evidence that the depth has been measured.

![Past light cone: 999.5, 1000 and 1000.5 light-year distances and their respective emission epochs, contrasted with a reference slice](assets/08-light-cone.svg)

*Illustrative geometry, not an astronomical observation. The reference slice is not on the past light cone.*

Two distinct problems follow. Within a volume, different sampled emission times may need alignment to one historical epoch. Between that epoch and a desired reference epoch, matter may have reacted, moved, cooled, decayed, or undergone other transformations. Those physical changes are not optical defects. They create a mismatch only if one uses a historical state as a description of a different time. The light-cone effect and the distinction between coeval and light-cone volumes already appear in specific cosmological simulations, such as [Datta et al. (2012)](https://academic.oup.com/mnras/article/424/3/1877/976663). DFID proposes to bring that time-aware perspective into a local and galactic environment workflow, without asserting a unique inverse.

## 03 — What the telescope measures versus what it infers

An integral-field spectrograph samples a spectrum for each angular spatial element. It produces two angular dimensions and a spectral dimension, not directly three spatial coordinates. A wavelength channel is not a depth coordinate. The spectrum can constrain velocity, composition and temperature with model-dependent uncertainties, while an angular image supplies context. Different physical structures may yield the same projected intensity.

DFID keeps the native detector record, calibrated observation space and latent physical model separate. Useful complementary data can include distance-tagged absorption, parallax, stellar extinction, radial velocity components, polarization, and repeated observations. The choice depends on the target and calibration budget. Even precise Doppler measurements do not identify distance in general. Correlated observations do not count as independent tracers.

![Native detector data, angular-spectral observation cube, independent tracer constraints and an uncertain 3-D physical volume](assets/09-observation-to-state.svg)

| Product | Contents | Evidence class |
|---|---|---|
| RAW | Detector x,y, channel, counts, time, flags, calibration ID | Recorded |
| OBS | Sky angle, wavelength, reception epoch, covariance; optional Stokes/visibility | Calibrated |
| LC | Latent physical state at retarded emission times; depth distributions and support | Inferred |
| REF | State evolved to a specified reference slice | Model-evolved |
| HIST | Earlier candidate states consistent with observations and dynamics | Retrodicted |
| FORE | Later candidate state distributions | Forecast |
| FP | Features, coverage and uncertainty at a specified scale and epoch | Derived |

The raw record is immutable. A reconstruction can never silently become a direct measurement, and a missing field is not a measured zero. Effective spatial resolution must be recorded separately from computational cell size. A 3-D scene can contain unresolved or entirely unconstrained cells. Better hardware may improve angular or spectral resolution without resolving every depth ambiguity.

The forward model, calibration and data products draw on [TRUTH](https://github.com/clickbytes/TRUTH/blob/main/docs/MASTER-RESEARCH.md), [ASAP](https://github.com/clickbytes/ASAP/blob/main/docs/INFORMATION-DISTORTION.md) and [GERG](https://github.com/clickbytes/GERG/blob/main/docs/PROGRAMME-WINDOW.md). See the [distortion contract](docs/DISTORTION.md). ESO's [MUSE instrument](https://www.eso.org/sci/facilities/develop/instruments/muse.html) is a real optical IFU precedent, not a delivered DFID component.

## 04 — The time-indexed 8D+F physical voxel

A physical voxel is a spatial support associated with a time-indexed state. Rather than a fixed three-dimensional pixel with a colour value, it can have multiple fields, distributions and evidence references. A timestamp identifies an epoch; it does not itself constitute a physical state. The logical state may contain many scalar parameters, vectors, tensors or graphs.

DFID adopts the proposed [FRACTALS 8D+F contract](https://github.com/clickbytes/FRACTALS/blob/main/docs/STATE_8D.md):

$$\mathcal V(\mathbf r,t)=\{G,C,Q,P,M,I,T,K;F\}.$$

| Domain | Example contents | Observation boundary |
|---|---|---|
| G — Geometry | Support, distance, reference frame, metric ID | Sky direction constrained; depth conditional |
| C — Causality | Arrival and emission times, event dependencies, light cone | Emission time depends on propagation and distance |
| Q — Quantum | Level populations, states, spin where applicable | Selected transitions, not complete remote quantum tomography |
| P — Energy/momentum | Mass, momentum, energy, dispersion, stress | Radial velocity and radiative proxies where supported |
| M — Composition | Elements, isotopes, molecules, charge states, fractions | Selected species and column/abundance estimates |
| I — Interactions | Effective laws, opacities, fields and model versions | Only observable-dependent field proxies |
| T — Thermodynamics | Temperature, pressure, density, phase, entropy | Diagnostic lines and continua with model dependence |
| K — Kinetics/history | Reaction rates, age, residence time, event lineage | Histories may be non-unique |
| F — Hierarchy | Parent/child support, scale, refinement and error | Computational hierarchy, not another physical axis |

![Time-indexed voxel anatomy: eight typed domains, hierarchy, field metadata and epoch versions](assets/10-voxel-anatomy.svg)

These are eight **information domains**, not eight spacetime dimensions. For each field retain value or distribution, units, frame, epoch, support, effective resolution, status, evidence class, uncertainty/covariance reference, source, calibration version, model, validity and transformation history. Status is one of KNOWN, ESTIMATED, UNKNOWN, NOT_APPLICABLE or CONTRADICTORY. A status does not replace a probability distribution or identify whether a quantity was observed or modeled.

The proposed profile carries observation, emission, reference and (where meaningful) formation epochs, proper-time intervals and the forecast horizon. A voxel is an Eulerian region: matter may enter or leave it. Dynamic voxel lineage tracks material populations or transport using fluxes and identifiers; it must not imply that a fixed cell follows the same atoms. A Lagrangian parcel or statistical population may be more appropriate for some processes. Parent/child refinement preserves integrated quantities without counting the same mass twice.

Resolution is multidimensional: angular/spatial resolution, spectral resolving power, temporal support and the identifiable physical parameters at each scale. More metadata and smaller cells do not automatically improve any physical resolution. The system can use sparse hierarchical blocks, hot/warm/cold arrays inspired by [BABE](https://github.com/clickbytes/BABE/blob/main/engine/state.py), and context/evidence records from [MATTER](https://github.com/clickbytes/MATTER). See [voxel contract](docs/VOXEL-8D.md) and [fictional voxel](examples/voxel.json).

## 05 — Distortion is multidimensional

DFID uses distortion as a reference-dependent family of measurement, propagation, selection and inference effects. **Matter-state temporal distortion (MSTD)** is a proposed DFID engineering label for a reference-epoch mismatch caused by actual physical evolution. It is not a new physical force, a universal aging law or an instrumental error. Evolution can be part of the phenomenon being measured.

| Family | Mechanisms | Response |
|---|---|---|
| Acquisition | Aberration, PSF/LSF, gain, pointing, integration, noise | Independent calibration and likelihood |
| Propagation | Absorption, scattering, lensing, redshift, light travel | Physical transport model; preserve genuine signals |
| Inference | Selection, censoring, projection, mixing, model bias, degeneracy | Alternative models, masks, covariance and controls |
| Evolution / reference epoch | Nuclear, chemical, thermal, dynamical, stellar, atmospheric, environmental changes | Model state transition and uncertainty |

![Four-family distortion atlas with separate measurement and physical evolution effects](assets/11-distortion-atlas.svg)

For a declared physical quantity q define a model-dependent epoch difference

$$\Delta q_{\mathrm{evol}}=q(s_{\mathrm{ref}})-q(s_{\mathrm{em}}).$$

This differs from measurement error relative to an independent reference. The first is a difference between inferred or modeled states. The second assesses a measurement or estimate against a known or qualified comparison. Both require units, reference, covariance and model uncertainty. A set of such differences is not a sum of unrelated temperatures, abundances, velocities and times. Normalized losses need a declared physical scale or covariance metric.

TRUTH maintains its D01–D14 register; DFID adds a local descriptive crosswalk for epoch mismatch: E01 nuclear/decay, E02 chemical, E03 thermal/phase, E04 ionization/EM, E05 motion/transport, E06 stellar/population, E07 atmospheric/geophysical, E08 environmental forcing. Mechanisms can be coupled; the categories are not statistically independent. In particular a changing abundance may result from transport or new production rather than decay. Compare competing explanations and measure complementary tracers.

ASAP reports specific pipeline and sample-selection differences; TRUTH reports archival and synthetic controls. Those records do not directly measure MSTD or validate a millennial forecast. See [ASAP information distortion](https://github.com/clickbytes/ASAP/blob/main/docs/INFORMATION-DISTORTION.md), [TRUTH distortion register](https://github.com/clickbytes/TRUTH/blob/main/docs/MASTER-RESEARCH.md) and [DFID crosswalk](docs/DISTORTION.md).

## 06 — Many physical clocks

The relevant question is not simply how many years have passed, but which processes can change the target on that interval. Nuclear decay, chemical reaction, cooling, recombination, orbital motion, crossing time, stellar evolution and atmospheric forcing have different characteristic times. Many stable nuclear species have no decay under the process being modeled. No universal half-life is assigned to all matter.

For a closed parent population with constant decay rate, no production or transport, and a proper-time interval Δτ,

$$N(\tau+\Delta\tau)=N(\tau) e^{-\lambda\Delta\tau}=N(\tau)2^{-\Delta\tau/T_{1/2}}.$$

In the static example Δτ ≈ 1000 years if motion and gravity corrections are negligible. These purely synthetic half-lives illustrate why a fixed lookback gap can affect different populations differently; they are not detections of particular isotopes.

| Synthetic half-life (years) | Parent remaining after 1000 years | Parent decayed |
|---:|---:|---:|
| 100 | 0.09765625% | 99.90234375% |
| 1000 | 50% | 50% |
| 10,000 | 93.3033% | 6.6967% |
| 1,000,000 | 99.9307% | 0.0693% |

![Calculated parent population fractions for hypothetical half-lives and characteristic-process clocks](assets/12-process-clocks.svg)

*Curves calculated using the closed-population equation; see [synthetic inputs and outputs](examples/decay-scenario.json). No real abundance measurements.*

For an open volume, a suitable reaction/transport model may have the schematic form

$$\partial_t n_i+\nabla\cdot(n_i\mathbf u_i)=\sum_r S_{ir}R_r+Q_i-L_i.$$

Here n is species density, u is transport velocity, S is the stoichiometric matrix, R denotes reaction rates, Q and L denote external sources and sinks. The actual solver must specify the reaction network, units, domain of validity, boundary flux, daughters, and relevant conservation laws. Disappearance from a voxel does not imply nuclear destruction.

A dimensionless screening parameter is $\chi_i=|\Delta t|/\tau_i$, for characteristic process time τᵢ>0 in consistent time coordinates. A small χ can justify a simple approximation only under bounded forcing and derivatives. Order-one χ motivates evolution modelling; large χ can motivate an equilibrium or statistical description if applicable. This is not a universal measure of chaos or forecast skill.

Radioactive chronometry already uses nuclear abundances and production-ratio assumptions, as illustrated by [Cayrel et al. (2001)](https://www.nature.com/articles/35055507). DFID proposes a process-specific, multi-domain workflow, not a claim that every isotope can be observed at astronomical distances. [NICEIL](https://github.com/clickbytes/NICEIL), [BABE](https://github.com/clickbytes/BABE) and [FRACTALS](https://github.com/clickbytes/FRACTALS) supply candidate model contracts and physical priors; [time-matters](https://github.com/clickbytes/time-matters) supplies scoped clock research and restrictions, not a replacement for relativity. [half-life-3](https://github.com/clickbytes/half-life-3) and [fate-of-carbon](https://github.com/clickbytes/fate-of-carbon) remain contextual references pending a separate interface audit.

## 07 — Reconstruction, interpolation, retrodiction and forecast

The name interpolation refers broadly to the intended instrument. Technically, interpolation estimates inside a sampled domain; extrapolation or forecasting estimates beyond it. Retrodiction infers earlier states using dynamics and observations, and is not generally equivalent to running dissipative dynamics backward. Data assimilation conditions a dynamic model on measurements. All outputs beyond received evidence remain conditional.

Let s be a latent history, θ parameters, M a model and H a light-cone observation operator. The operator includes geometry, radiative transfer, calibration and the detector likelihood, and is evaluated on actual sampling supports. Given measured data y,

$$p(s,\theta,M\mid y)\propto p(y\mid s,\theta,M)p(s,\theta,M).$$

A reference-epoch estimate uses transition model $p_M(s_*\mid s,\theta,\xi,\Delta t)$, where ξ is uncertain forcing. Integrate over the inferred initial states, parameters, models and forcing, rather than selecting one visually attractive history. For a coupled problem the evolution must include boundary exchange and correlations between spatial supports. Bayesian large-scale structure reconstruction, for example [Jasche & Wandelt (2013)](https://doi.org/10.1093/mnras/stt449), illustrates probabilistic physical inference in a particular regime; it does not guarantee local material reconstruction.

![Conditional histories and forecasts from light-cone observations, with separate emission and reference epochs](assets/13-epoch-reconstruction.svg)

*Illustrative trajectories only; line count is not probability and shading is not a calibrated confidence interval.*

The proposed operational loop is to freeze the target and loss; gather observations and calibrations; define competing latent models; fit observations in their native space; align time slices if needed; propagate ensembles; score predictions and identifiability; export evidence and uncertainty; choose a follow-up measurement. A synthetic observation engine evaluates the candidate states against the original detector data, not merely against a pleasing image. PRISM's sensitivity and singular-value tools help identify blind directions and design measurements. A model prior is not an independent photon measurement.

The forecast horizon is specific to a quantity, decision, model and validated loss. A horizon can be declared only after tests support it; otherwise it is unvalidated. Compare persistence (no change), simple physics and richer models at equal data and budget using appropriate scoring rules, error and coverage where references exist. An ensemble may narrow or broaden depending on new constraints and dynamics; do not assume monotonically increasing uncertainty. See [temporal reconstruction](docs/TEMPORAL-RECONSTRUCTION.md) and [PRISM mathematics](https://github.com/clickbytes/PRISM/blob/main/docs/MATHEMATICS.md).

## 08 — Worked example: a one-light-year volume at 1000 light-years

The same fictional target now goes through the instrument concept. Its sky footprint is approximately 3.44 arcminutes, but distance-tagged data are required for depth. It may contain no star or planet; no particular population is asserted. An angular mosaic can guide acquisition, with a smaller science region selected for the desired observable.

![One-light-year cube: measured angular field, two admissible depth arrangements, epoch alignment, physical evolution and evidence-linked fingerprint](assets/14-cube-worked-example.svg)

| Step | Proposed operation | Output and boundary |
|---|---|---|
| 1 | Set target, support, coordinate frame and accuracy | Requested 1 ly³ model; not measured depth |
| 2 | Acquire spectra, imaging and distance-tagged tracers | Native observations and calibration covariance |
| 3 | Fit competing cloud geometry and populations | Partial physical posterior; retain ambiguity |
| 4 | Attach emission-time distributions | Approximate one-year face-center span in this geometry |
| 5 | Align to common historical slice | Coeval estimate conditional on dynamics |
| 6 | Evolve ~1000 years to a defined reference slice | Alternative histories; uncertain forcing |
| 7 | Export supported features and uncertainty | State/epoch/resolution/evidence-linked fingerprint |
| 8 | Assess a candidate next measurement | Expected reduction of uncertainty at stated cost |

A representative synthetic region can carry estimated temperature and radial velocity while pressure, isotope fraction and some depth remain unknown. The illustrative decay calculation in section 06 is separate; it does not imply that these isotopes were measured here. Consider two clouds with identical projected column maps but different depths: a velocity component alone need not distinguish them. Distance-dependent stellar extinction or multiple background probes could help; if the alternatives remain consistent with the data, both must be retained.

A spatial block is refined only when observations or a justified numerical model support the relevant observable and compute budget. An adaptive structure can cover bigger scales without uniformly populating every cubic light-year at high resolution. The requested cube is an example of a modeling support, not a scanner capable of reading every constituent. [Scenario inputs](examples/cube-scenario.json), [scenario descriptions](docs/SCENARIOS.md) and the [supplemental mission view](assets/06-mission.svg) preserve this distinction.

## 09 — Exoplanet atmosphere: estimating the unobserved reference epoch

A separate fictional planet 1000 light-years away illustrates another application. An observed transit or emission spectrum constrains atmospheric properties at the corresponding historical epoch. Atmospheric retrieval can infer plausible compositions, temperature structures and cloud/aerosol properties where the spectrum supports them; parameters can remain correlated or unconstrained. [Madhusudhan's review](https://arxiv.org/abs/1808.04824) describes this established inverse problem.

![Fictional exoplanet: historical spectrum, alternative retrievals, three forcing scenarios and unknown present weather](assets/15-atmosphere-forecast.svg)

The proposed next stage is forward evolution of atmospheric ensembles to a chosen later epoch. It would require stellar radiation and activity, planetary properties, photochemical networks, escape, circulation or climate statistics, atmospheric reservoirs, and surface or interior source and sink assumptions. Three plausible illustrative branches are stable forcing, increased UV activity, and an unconstrained major event. The latter may make any useful forecast impossible for a particular quantity.

Long-term atmospheric scenarios are not forecasts of exact present clouds, storms or local weather after a millennium. The simulation cannot infer an unobserved biological or geological source from a single ambiguous spectrum. It cannot certify life, habitability or present composition. Where model and forcing uncertainty dominate, the result must say so. No numerical atmosphere change is asserted here.

Validation would compare simpler chemical/persistence models with more complete models in appropriate hindcasts, local analogues and synthetic known-truth tests, with independent data where available. These do not directly verify the distant present. TRUTH's exoplanet catalogue and [findings register](https://github.com/clickbytes/TRUTH/blob/main/FINDING.MD) motivate paired observations and explicit noise/covariance, not a proven atmospheric predictor. [Scenario contract](docs/SCENARIOS.md).

## 10 — Galactic spatiotemporal fingerprints

The principal scientific product is a scale-specific distribution of environment features, rather than a single image or a universal similarity number. A temporal fingerprint includes possible evolution of the feature distributions and characteristic process times. Two regions can look alike while having very different dynamics; conversely similar environments may appear different due to inclination, dust, resolution or the epoch observed.

GERG's [Galactic Fingerprint programme](https://github.com/clickbytes/GERG/blob/main/docs/PROGRAMME-WINDOW.md) provides the mission reference. Its SOL-500 template is a sphere of radius 500 light-years (see [GERG C-0003](https://github.com/clickbytes/GERG/blob/main/claims/C-0003.md)); the radius, location, epoch and population definitions remain parameters. DFID's one-light-year cube is a separate small modelling example, not the SOL-500 geometry. Aggregate or compare matched supports and effective resolution before ranking candidates.

| Feature family | Examples |
|---|---|
| Structure | Stellar populations, gas phases and surface/volume density, dust, disc position |
| Composition | Metallicity, molecular/atomic tracers, isotope information if supported |
| Kinematics | Rotation, radial velocity distribution and dispersion |
| Environment | Radiation field, temperature, density, extinction law |
| Evolution | Stellar age distribution, formation rate, process timescales and conditional trajectory |

![Solar-neighbourhood reference, schematic candidate fingerprints, missing features and conditional rank ambiguity](assets/16-fingerprint-mapping.svg)

*All candidates are fictional. Bars and ranks are schematic, not catalogued targets or probabilities of life.*

For shared comparable features define a difference Δf and supported covariance CΔ; a candidate distance is

$$D^2=\Delta f^\mathsf{T}C_\Delta^+\Delta f.$$

Use a declared basis and units, account for shared data correlations and restrict to supported covariance directions; exact constraints and missing directions require separate handling. A pseudoinverse is not permission to hide differences in zero-variance directions. Without calibrated covariance or a specified alternative distribution metric, do not report a quantitative score. A similarity score is not a probability of habitability.

The workflow compares observed-space features first using matched selection and observational operators; then compares latent features and common-epoch model estimates separately; finally, where justified, compares trajectory distributions over declared intervals. A candidate may resemble the Solar environment at a different stage of its evolution. Cross-epoch matching must specify epoch ranges and avoid searching over arbitrary time shifts until a coincidence appears. Report masks, effective dimension, scale, uncertainty, rank stability, prior sensitivity and chance matches. Insufficient coverage is different from dissimilarity.

A candidate programme might compare local Milky Way regions, then matched-scale regions of M31 using independent complementary tracers and GERG's depth workflow. The comparison may fail as an identifiable task. No target ranking, life detection or novel galactic environmental result is claimed here. [Fingerprint design](docs/FINGERPRINTS.md) and [fictional feature example](examples/fingerprint-example.json).

## 11 — The observatory

The reference instrument is a modular reflecting telescope with independently calibrated optical/spectral arms, contextual imaging, and off-instrument computation. An observable and error budget determine the aperture, passband, resolving power and acquisition strategy. The concept does not require one detector to span radio through gamma rays. External radio, IR, astrometric or other facilities can supply complementary observations under their own calibration contracts.

![Conceptual reflecting telescope cutaway with science beam, independent reference, context arm and compute rack](assets/01-observatory.svg)

For an illustrative circular aperture of 2 m at wavelength 550 nm the Rayleigh separation 1.22λ/D is about 0.069 arcseconds. It corresponds to roughly 2.1 AU transverse at 100 ly, or 21 AU at 1000 ly, before seeing, throughput, noise, detector sampling and other constraints. It does not resolve material at molecular scales or recover geometric depth. A selectable region of roughly two megapixels may reduce readout and processing costs; a gigapixel focal plane is merely a design-space example, not a requirement or a means of beating diffraction.

Science light passes the aperture, foreoptics, spatial sampling and spectral separation into a calibrated detector. A guide/context arm and independent lamp, etalon or comb constrain pointing, wavelength and response as appropriate. Physical throughput, beam-split losses, PSF, LSF, dark current, gain, nonlinearity, clock and detector masks must be represented in the native measurement model. A reference arm is not a universal calibration. [TRUTH hardware](https://github.com/clickbytes/TRUTH/blob/main/docs/HARDWARE.md), [SENSILICA](https://github.com/clickbytes/SENSILICA) and [ASAP-SPACE-FINGERPRINTS](https://github.com/clickbytes/ASAP-SPACE-FINGERPRINTS) motivate the architecture; none is a manufactured DFID component. [Detailed instrument concept](docs/ARCHITECTURE.md).

## 12 — The computer: active memory and optional quantum acceleration

DFID maintains many spatial supports, physical fields, model alternatives and epochs. The reference is conventional CPU/GPU processing. A sparse hierarchy, explicit field status and local origins permit fine detail where justified while leaving unknown regions sparse. CPU control handles provenance, calibration and scheduling; GPU/CUDA handles bulk forward projection, adjoints, ensemble dynamics and numerical inference. The sensor front end may use bounded FPGA/ASIC buffering and timestamping; the raw archive stays immutable.

![Classical CPU/GPU and evidence store, optional NOVA-X active memory, separate QPU and optical quantum links](assets/04-compute.svg)

| Configuration | Role |
|---|---|
| DFID-C | Classical acquisition and CPU/GPU reference; archive replay is proposed |
| DFID-A | C plus optional programmable near-memory engines; compare equal algorithms and accuracy |
| DFID-X | A plus optional QPU experiment; optical quantum links are a separate optional research branch |

A logical active-memory block is not a processor in each DRAM bit. NOVA-X PCA proposes shared engines near banks, bounded microcode, event-triggered execution, logical/physical granularity and explicit communication costs. A voxel or tile descriptor carries ownership, epoch, version, dirty mask, program ID, authorized dependencies and budget. A calibration update may trigger a local stencil, residual reduction, staged write of a derived result and notification of dependents. Raw measurements are never overwritten. Global and nonlocal inference remains a suitable CPU/GPU workload. Account for communication, queue overflow, ECC, coherence, metadata, atomic commits and protection. Existing NOVA-X semantic and analytical models are not fabricated active-memory devices.

At 128 bytes per illustrative voxel header, a 256³ grid alone takes 2 GiB and 512³ takes 16 GiB, excluding spectra, covariance, ensembles, indices and scratch space. An illustrative desktop prototype envelope is 16 CPU cores, 128 GB RAM and RTX 3070 Ti; no performance measurement is claimed. A full galaxy cannot be simultaneously resolved to molecules by increasing memory.

An optional QPU may test a small observation-selection or reduced-model sampling problem only after profiling a classical bottleneck. A fair comparison includes encoding, data preparation, transfer, circuit depth, shots, noise, decoding and full time/energy/cost at equal quality. It is not an assumption of quantum advantage, qRAM or a way of recovering unreceived evidence. Quantum-assisted optical interferometry is a distinct possible technology requiring coherent optical links, memories, timing, losses and classical communication. See [Gottesman et al. (2012)](https://doi.org/10.1103/PhysRevLett.109.070503). [NOVA-X PCA](https://github.com/clickbytes/NOVA-X/blob/main/research/pca/ACTIVE_MEMORY.md), [Architect](https://github.com/clickbytes/NOVA-X/blob/main/research/pca/architect/README.md), [MOSAIC](https://github.com/clickbytes/MOSAIC) and [compute contract](docs/COMPUTE.md).

## 13 — Research portfolio: integrate, do not duplicate

![Portfolio ownership graph: observation, state, time, fingerprints and computational fabric feed DFID](assets/05-portfolio.svg)

The portfolio contains complementary projects. DFID owns the proposed observatory design, evidence interface, worked scenarios and visual presentation. Scientific methods, datasets, claims and experiment histories remain in the responsible source projects. No duplicated solver, compulsory checkout, recursive submodule or new fundamental-physics theory is part of this proposal.

| Interface | Upstream ownership |
|---|---|
| Calibrated observation, distortion, acquisition | [TRUTH](https://github.com/clickbytes/TRUTH), [ASAP](https://github.com/clickbytes/ASAP), [ASAP-SPACE-FINGERPRINTS](https://github.com/clickbytes/ASAP-SPACE-FINGERPRINTS) |
| State and matter evolution | [FRACTALS](https://github.com/clickbytes/FRACTALS), [BABE](https://github.com/clickbytes/BABE), [NICEIL](https://github.com/clickbytes/NICEIL), [MATTER](https://github.com/clickbytes/MATTER) |
| Inverse problem, fingerprints and measurement selection | [GERG](https://github.com/clickbytes/GERG), [PRISM](https://github.com/clickbytes/PRISM) |
| Time and physical dependencies | [time-matters](https://github.com/clickbytes/time-matters), [SEED-G](https://github.com/clickbytes/SEED-G), [Objectivity](https://github.com/clickbytes/SPECIAL-THEORY-OF-OBJECTIVITY) — scoped, conditional |
| Compute and sensor co-design | [NOVA](https://github.com/clickbytes/NOVA), [NOVA-X](https://github.com/clickbytes/NOVA-X), [MOSAIC](https://github.com/clickbytes/MOSAIC), [SENSILICA](https://github.com/clickbytes/SENSILICA) |
| Coordination | [LINKZ](https://github.com/clickbytes/LINKZ), [portfolio index](https://github.com/clickbytes/clickbytes) |

[Dependencies and evidence ownership](docs/DEPENDENCIES.md) distinguish established methods, reported upstream work, proposed integration and optional unvalidated hardware. Shared datasets do not imply independent replications. Other hypotheses are not promoted to baseline physics.

## 14 — Feasibility, validation and roadmap

| Level | Current interpretation |
|---|---|
| Established techniques | Finite light travel, calibrated IFUs, radioactive decay, Bayesian inference, domain-specific atmosphere retrieval |
| Upstream work | Reported archival replay and synthetic tests in TRUTH/ASAP; GERG depth/fingerprint work; FRACTALS and PCA contracts; scope and limitations retained |
| Proposed integration | DFID time-indexed voxel, epoch mismatch model, scenarios, fingerprint matching and optional follow-up design |
| Unvalidated hardware | DFID-specific optics, active memory, QPU and quantum links; no manufactured instrument or verified advantage |

An eventual evaluation would start with synthetic truth including identical projections of distinct 3-D geometries and known evolution. Then replay archival data, verify calibration and uncertainty, compare independent tracers, test forecasts on held-out epochs or suitable simulations, compare against persistence and simpler models, and measure CPU/GPU performance. Active memory and QPU are subsequent optional gates. Negative findings must stay visible; if a variable or trajectory is not identifiable, abstain rather than fill it. A 1000-year remote forecast cannot be directly validated against that distant present today; hindcasts and local analogues only test scoped model properties.

The **concept and figure atlas** now include a synthetic CLI pilot for geometry, ambiguous projections and virtual scheduling. The proposed observational and hardware studies remain open. No physics discovery, measured hardware speedup, verified digital twin, universal matter decoder, exact planetary weather or life detection is claimed. No physical dimensions beyond the standard coordinate model are asserted.

[Implementation and research flow](docs/IMPLEMENTATION-FLOW.md) · [CLI simulator](sim/README.md) · [Research programme](docs/RESEARCH-PROGRAMME.md) · [Graph plan](docs/GRAPH-PLAN.md) · [Temporal reconstruction](docs/TEMPORAL-RECONSTRUCTION.md) · [Scenarios](docs/SCENARIOS.md) · [References](docs/REFERENCES.md) · [Figure gallery](assets/README.md) · [Agent handoff](AGENTS.md)

**DFID seeks not to see beyond the light cone, but to reason responsibly from the light that has arrived.**

## Related research proposal

[Material time — light-cone timing controls](docs/material-time.md) describes the proposed comparison and its limits.
