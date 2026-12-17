# Material time — light-cone timing controls

Proposed work · 2026-12-17 · DFID

[Shared protocol and project map](https://github.com/clickbytes/SPECIAL-THEORY-OF-OBJECTIVITY/blob/main/docs/material-time.md)

## R11 · Preserve the clock attached to each quantity

Keep detector arrival time in RAW/OBS, the emission event in LC, the chosen comparison epoch in REF and source proper intervals in HIST. Tag FORE as conditional. A fingerprint must retain the transformation history and uncertainty of its inputs.

For successive pulses from a stable source at effectively constant redshift, use Δt_obs = (1 + z) Δτ_emit when z already accounts for the complete frequency transfer. Verify that a separate Doppler multiplier cannot be applied twice. Repeat with a changing path and require an explicit transfer model.

Compare synthetic intrinsic evolution against propagation delay, cadence and selection effects. Mask unknown intervals. Keep MSTD exploratory and exclude any automatic ageing correction or unique reconstruction from a single spectrum. No simulator or evidence gate changes.
