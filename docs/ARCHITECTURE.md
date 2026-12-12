# DFID architecture — optical head to physical volume

Status: concept, not mechanical design, not procurement specification. Dimensions are illustrative. Start with one target and one well-calibrated passband. No platform, funding, aperture, detector material or launch decision has been made.

![Observatory](../assets/01-observatory.svg)

## Reference instrument
DFID-C is a ground-based modular reflecting telescope concept, with a folded optical bench and off-instrument computing. A ground demonstrator avoids coupling instrument feasibility to launch or cryogenic requirements. A space variant is optional for inaccessible wavelengths and stable environment; not a promised single telescope covering radio through gamma rays.

| Module | Interface / function | Limits |
|---|---|---|
| O1 primary + secondary | Collect and direct light; illustrative 2 m aperture, focal length 20 m (f/10) | Mass, coating, obscuration, diffraction and seeing constrain design |
| O2 metrology + guide | Wavefront, encoders, temperature, vibration, pointing, atmosphere | Calibrate PSF by wavelength, field and epoch |
| O3 foreoptics | Field stop, adaptive optics if justified, selectable crop, beam routing | Photon sharing and throughput must be budgeted |
| O4 IFU | Lenslets, image slicer or fibres into grating; select technology by band | Measures angular x,y and wavelength, not geometric depth |
| O5 reference | Separate lamp/etalon/comb, dark and flat, sky reference | Wavelength anchor does not imply absolute flux |
| O6 detector | CCD/sCMOS for frames, optional band-appropriate photon-event detectors | QE, noise, saturation, jitter, dead time, dark counts; no generic perfect sensor |
| O7 sensor processor | FPGA/ASIC buffering, timestamps, quality flags; raw stream preserved | SENSILICA is co-design input, not a delivered astronomy ASIC |
| O8 observation fabric | Immutable data, processing ledger, CPU/GPU, optional active memory | MATTER context contract; physical model remains external |
| O9 optional quantum module | Separate QPU service or coherent optical link research | Cryostat, controls, transmission losses and classical communication |

### Crop-first observing
A large focal-plane mosaic can be used for acquisition, guiding and context, with a smaller selectable region of interest for long exposures or spectral mapping. A reference conceptual crop is 2048 × 1024 (~2.10 million pixels), not a claim of effective spatial resolution, not necessarily an IFU spaxel grid. A gigapixel focal plane is an optional stress case, not a requirement. Select sensor sampling from PSF/Nyquist and science, not a megapixel target. Cropping reduces readout and processing, not diffraction or physical mixing. Record uncropped pointing/calibration context and selection probabilities.

### First-order optical bounds (illustration only)
At 550 nm and diameter 2 m, Rayleigh separation 1.22 lambda/D ≈ 0.069 arcsec in an ideal circular aperture. At 2 m diameter and 20 m focal length a 5 micrometre pixel subtends about 0.052 arcsec; that sampling would be too coarse to Nyquist-sample the ideal diffraction pattern at 550 nm, so change optics/pixel scale where needed. At 100 ly, 0.069 arcsec is ~2.1 AU transverse; at 1000 ly, ~21 AU. Seeing, aberrations, detector sampling and sensitivity can make effective resolution much worse. No inference turns this into molecule-scale remote imaging.

For multiple apertures a projected baseline B sets a characteristic interferometric angular scale of order lambda/B, with actual resolution and image fidelity depending on coverage, wavelength, visibility SNR and calibration. Optical coherence is not available after arbitrary intensity-only detection.

## Observation modes
1. Local stellar and interstellar field: parallax and absorption on multiple distance-tagged sightlines; infer column densities and depth intervals, not a complete 3-D gas map.
2. NGC 628 / MUSE archive: replay the same native aperture and spectrum used by TRUTH, then compare independently calibrated apertures and covariance.
3. M31: combine HI velocity and resolved-star extinction constraints using GERG; display depth ambiguity.
4. Exoplanet spectroscopy: separate stellar contamination and instrument noise; unresolved spectra are not maps of surface voxels. Reuse TRUTH's paired-visit controls, not invented biosignatures.

## Mission sequence
Select observable and accuracy → forecast photons/background and information → point and calibrate → acquire native counts → estimate calibration nuisance parameters → forward fit → inspect non-identifiability → request follow-up observation if justified → export evidence-linked physical volume. Preserve both measurement epoch and inferred emission epoch; later-time extrapolation is separately labeled.

## Three implementation envelopes
C: current methods, offline data replay. A: local active memory hardware exploration after a CPU/GPU baseline. X: optional quantum computation or quantum-assisted interferometry after a resource/feasibility gate. No performance number transfers between variants by assumption.

See [distortion](DISTORTION.md), [8D model](VOXEL-8D.md) and [compute](COMPUTE.md).

## v0.2 mission-first integration
The acquisition head serves the primary mission of comparable galactic environments. Specify target support, reference epoch and quantities of interest before optics. Follow raw → OBS → LC → REF/HIST/FORE → FP; add optional external distance-tagged tracers and adaptive observation feedback. Use the same raw-data and calibration contract for every variant. The 1 ly cube at 1000 ly has ~3.44 arcmin transverse extent, not a direct depth scan. See [temporal reconstruction](TEMPORAL-RECONSTRUCTION.md), [fingerprints](FINGERPRINTS.md) and [scenarios](SCENARIOS.md). Faster-than-light sensing is not a DFID mission. No change to instrument feasibility status.
