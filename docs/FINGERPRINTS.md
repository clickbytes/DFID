# Galactic spatiotemporal fingerprints
![Matched feature comparison](../assets/16-fingerprint-mapping.svg)

Primary mission: identify and compare galactic environments resembling a declared Solar-neighbourhood reference. GERG owns the [Window programme](https://github.com/clickbytes/GERG/blob/main/docs/PROGRAMME-WINDOW.md) and [SOL-500 geometry](https://github.com/clickbytes/GERG/blob/main/claims/C-0003.md): sphere radius 500 ly; actual template and population parameters remain upstream. The 1 ly cube is an independent modelling support; never compare it unqualified with a 500 ly-radius region.

## Feature contract
Per feature: definition and units, support geometry, scale, effective spatial/spectral/temporal resolution, frame/epoch, selection and completeness, posterior distribution, covariance and source/method IDs, evidence class and missing mask. Structural: stellar population, atomic/molecular gas, dust; chemical: metallicity, tracer abundance; kinematic: velocity and dispersion; environmental: radiation, extinction, density/temperature, disc location; temporal: age distribution, formation rate, characteristic times and possible changes. Nuclear or atmosphere features only if constrained. Missingness is not zero. Separate feature availability from value.

## Three comparisons
1. OBS: compare observed quantities on matched support, resolution and selection; use a synthetic observation operator to assess which apparent differences are observational.
2. REF: compare latent distributions after alignment to a specified reference epoch, with model and forcing uncertainty.
3. TRAJ: compare possible feature trajectories over declared epochs, with predeclared time-shift bounds and multiple-testing controls; two similar snapshots do not establish similar histories.

Use shared comparable features and declared units/basis. Candidate distance D²=delta^T C_delta^+ delta on supported covariance directions only, with C_delta=C_A+C_B−C_AB−C_BA when estimates share data. Handle exact constraints and missing directions separately; never hide a discrepancy in a singular null direction. A posterior distribution metric may be chosen instead. If covariance is absent, do not calculate this score. Rank stability under alternate models, selection, missingness and prior sensitivity; calibrate chance matches and evaluate held-out regions. Return insufficient coverage or ambiguous rank where appropriate. No similarity score is a life probability.

## Proposed sequence

The [evidence handoff](FINGERPRINT-EVIDENCE-PLAN.md) maps the C-series controls to an OBS dry run.
Reference SOL-500 → local Milky Way candidate supports → matched-scale M31 candidate supports → calibrated observations → inverse modelling → declared epoch alignment → uncertainty-aware feature comparison → candidate next tracer with expected benefit per cost. No actual region ranking in this concept. Use GERG/ASAP/PRISM/TRUTH; see [upstream map](DEPENDENCIES.md) and [fictional example](../examples/fingerprint-example.json).
