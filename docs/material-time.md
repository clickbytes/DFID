# Material time — light-cone timing controls

Proposed work · 2026-12-17 · DFID

[Shared protocol and project map](https://github.com/clickbytes/SPECIAL-THEORY-OF-OBJECTIVITY/blob/main/docs/material-time.md)

## R11 · Preserve the clock attached to each quantity

Keep detector arrival time in RAW/OBS, the emission event in LC, the chosen comparison epoch in REF and source proper intervals in HIST. Tag FORE as conditional. A fingerprint must retain the transformation history and uncertainty of its inputs.

For successive pulses from a stable source at effectively constant redshift, use Δt_obs = (1 + z) Δτ_emit when z already accounts for the complete frequency transfer. Verify that a separate Doppler multiplier cannot be applied twice. Repeat with a changing path and require an explicit transfer model.

Compare synthetic intrinsic evolution against propagation delay, cadence and selection effects. Mask unknown intervals. Keep MSTD exploratory and exclude any automatic ageing correction or unique reconstruction from a single spectrum. No simulator or evidence gate changes.


## Material Time checkpoint MT-2026-12-18

**Status: exploratory research and handoff, not a promoted empirical claim.** Source snapshot: [STO @ 9e19539](https://github.com/clickbytes/SPECIAL-THEORY-OF-OBJECTIVITY/commit/9e1953938ad36d70dc777232de540513f7872fb1); [live programme index](https://github.com/clickbytes/SPECIAL-THEORY-OF-OBJECTIVITY/blob/main/docs/material-time.md).

| Shared finding | Evidence and limitation |
| --- | --- |
| Differential-clock contrast K | [40/40 synthetic checks](https://github.com/clickbytes/SPECIAL-THEORY-OF-OBJECTIVITY/blob/9e1953938ad36d70dc777232de540513f7872fb1/docs/material-time/pilot-results.md); a physical channel offset and uncalibrated differential gain are indistinguishable. A common time factor cancels from K. |
| Branching rates | [Synthetic mixed-state example](https://github.com/clickbytes/SPECIAL-THEORY-OF-OBJECTIVITY/blob/9e1953938ad36d70dc777232de540513f7872fb1/docs/material-time/branching-results.md), K≈1.0153 under the SR null due to selection/loss; single-state hazard assumptions matter. |
| Collider acceptance | [80 million generated synthetic events](https://github.com/clickbytes/SPECIAL-THEORY-OF-OBJECTIVITY/blob/9e1953938ad36d70dc777232de540513f7872fb1/docs/material-time/collider-results.md); matched correction recovered injected effects in the specified toy model; real detector performance is not inferred. |
| NA62 and alternatives | [Kaon screen](https://github.com/clickbytes/SPECIAL-THEORY-OF-OBJECTIVITY/blob/9e1953938ad36d70dc777232de540513f7872fb1/docs/material-time/kaon-anomaly-screen.md), [LEP/LHCb data plan](https://github.com/clickbytes/SPECIAL-THEORY-OF-OBJECTIVITY/blob/9e1953938ad36d70dc777232de540513f7872fb1/docs/material-time/particle-scale-data.md); no event-level data acquired or new anomaly established. |
| Scale extension | [Clock design](https://github.com/clickbytes/SPECIAL-THEORY-OF-OBJECTIVITY/blob/9e1953938ad36d70dc777232de540513f7872fb1/docs/material-time/scale-and-clock-design.md), [moving OH− molecules](https://github.com/clickbytes/SPECIAL-THEORY-OF-OBJECTIVITY/blob/9e1953938ad36d70dc777232de540513f7872fb1/docs/material-time/molecular-beams.md); internal-state rates measured, but unmatched boost/conditions and insufficient precision. |

All four STO scripts were rerun with identical JSON output in the same environment; remote CI did not execute test steps. Neither local repeatability nor reuse in this project counts as independent validation. No empirical universality bound, biological exemption from relativity, or change of accepted physics follows.

### Local implications and next action

Add the acceptance slope and collider truncation examples to the distortion catalogue as synthetic acquisition/inference confounds, not new astrophysical anomalies. R11 next: carry source-proper time, observer arrival time and propagation/selection as independently tagged fields; inject a time-stretched pulse and a changing source population through the RAW→OBS→LC→REF chain. Require blind recovery, calibration covariance and no redshift double-counting. Molecular OH− and nuclear/optical clocks motivate distinct local evolution channels but do not validate past-light-cone inversion or a universal ageing correction.

### Maintenance and provenance

At each local research handoff, compare the pinned checkpoint above with the live programme index. For a changed upstream result, record its immutable revision, evidence status, shared data roots, local applicability, affected assumptions and next test in this document or the project's canonical records. Keep prior checkpoints and negative results. If no local consequence exists, explicitly record that disposition rather than importing a claim. Use reviewed PRs; do not silently change dependency pins or accepted claims. The live link is a discovery path, not evidence that local synchronization has run automatically.
