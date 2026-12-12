# Distortion: observation, physical transport, inference
![Evidence pipeline](../assets/03-pipeline.svg)

ASAP defines information distortion as systematic change in an inferred result when observation, selection or reconstruction changes relative to a stated reference. TRUTH supplies a 14-entry register and a detector design contract. GERG separates generator, forward distortions, inverse solver and comparison. DFID is their instrument-level presentation, not a new distortion theory.

For photon count bins i, y_i ~ Poisson(mu_i), mu = D M A P S(s) + b, with appropriate separate readout noise, saturation and masked pixels. P is physical propagation (radiative transfer, Doppler, redshift, light-cone delay); A optics and aperture; M material response; D detection. Calibration parameters and noise may be correlated. Coherent channels use a field model rather than this intensity-only equation.

| Register | Effect | Witness | DFID response |
|---|---|---|---|
| D01–02 | pointing, aberration, PSF and mixing | guide, PSF stars, field maps | fit optics, retain resolution limit |
| D03–04 | wavelength drift, LSF, flat, gain, nonlinearity | independent spectral/flux references | estimate response and covariance |
| D05–06 | atmosphere, dust, sky; temperature/pressure/vibration | sky, guide, telemetry | distinguish physical foreground from instrument environment |
| D07–08 | shot/read noise, dark, timing, integration | darks, clocks, repeated exposures | uncertainty and traceable timing, not deterministic reversal |
| D09 | polarization/phase loss | appropriate calibration, coherent reference | measure supported components only |
| D10–11 | selection, censoring, nonlinear fitting/mixing | known inclusion, full field and native-pixel controls | audit, replay, alternate estimators |
| D12–13 | redshift, lensing, latent history degeneracy | distance, geometry, multiple tracers | forward physical model; do not erase real signals |
| D14 | causal timing and prediction leakage | randomized fresh event and vacuum reference | no new information before causal arrival; prediction separate |

## Quantities and gates
For stated target q and reference q_ref report delta=q_hat−q_ref, signed bias, RMSE, uncertainty and coverage. Use appropriate units (dex, m/s, flux, seconds, etc.). A pipeline disagreement is not a measure of absolute truth. Define survival and loss per observable; do not aggregate incompatible distortion metrics without a declared normalization.

- TRUTH's register reports archival replay of 705 pixels × 57 channels for NGC 628 using two downloads of the same product; not independent hardware validation. It also reports synthetic identical 2D projections of different 3D states. Source: [FINDING.MD](https://github.com/clickbytes/TRUTH/blob/main/FINDING.MD).
- ASAP reports reduction-dependent oxygen proxy disagreement and population selection effects; these are not direct estimates of total instrument distortion. Source: [information distortion](https://github.com/clickbytes/ASAP/blob/main/docs/INFORMATION-DISTORTION.md).
- GERG's HI depth problem motivates complementary tracers; a line-of-sight spectral measurement is not unique depth. Source: [Window](https://github.com/clickbytes/GERG/blob/main/docs/PROGRAMME-WINDOW.md).

## Calibration loop
Immutable raw archive → fit independent calibration → infer latent field → simulate predicted native measurements → residuals/coverage → update model or obtain independent observations. Keep discovery and validation splits by object or visit, prevent prior leakage, preserve negative tests. Maintain provenance for each transform and covariance. For paired comparisons use equal exposure/photons, data and resources; label simulated or archival reference. A prettier render is not evidence of improvement.

## Light-cone and history
Use a declared time coordinate and reference frame; for nearby static approximation t_emit=t_obs−d/c. In cosmological cases compute light travel and lookback in a declared model; do not substitute a simple static Euclidean distance universally. Evolution to a common epoch is a forecast conditional on models and incomplete state. Nuclear decay, population evolution, redshift and instrumental distortion are distinct. No FTL correction, deterministic lost-information recovery or universal matter age correction is claimed.

## v0.2 — MSTD crosswalk
![Distortion atlas](../assets/11-distortion-atlas.svg)
Matter-state temporal distortion (MSTD) is a proposed engineering term: using historical matter state to represent another epoch creates a reference-dependent mismatch. The physical change itself is not a measurement error. Keep acquisition, propagation, inference and evolution separate. For quantity q define delta_evol=q(s_ref)−q(s_em); both estimates may be uncertain and correlated. No arbitrary sum across units. TRUTH D01–D14 remains upstream; DFID local E codes are descriptive (not replacements):

| E code | Physical evolution | Related upstream boundary |
|---|---|---|
| E01 | nuclear / radioactive decay | D13 history, reaction and transport |
| E02 | chemical reactions | D11 mixing, D13 history |
| E03 | thermal / phase | D13 history, distinct from D06 instrument environment |
| E04 | ionization / EM | D09 polarization/phase, D13 |
| E05 | motion / transport | D12 Doppler and geometry, D13 |
| E06 | stellar / population | D10 selection, D13 |
| E07 | atmosphere / geophysics | D05 physical propagation, D13 |
| E08 | external forcing / boundary | D13, model uncertainty |

Coupled, not additive independent errors. No universal half-life. D14 is a causal boundary and prediction-leakage control, not a DFID mission. Do not infer earlier/later states uniquely. See [temporal reconstruction](TEMPORAL-RECONSTRUCTION.md) and [calculated synthetic decay example](../examples/decay-scenario.json).
