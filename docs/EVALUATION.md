# S05 and S06 evaluation contracts

These console commands audit external tables. They consume predictions or feature estimates already produced by an approved upstream method. The included fixtures use hand-written numbers to exercise decision rules. No solver, archive integration or inference about real objects is included.

From the sim directory after a Release build, run the two fixtures and the controls.

```sh
./dfid forecast-score protocols/s05-control.json
./dfid rank-score protocols/s06-control.json
python3 tests/evaluation.py
```

All fields in the [forecast](../sim/protocols/s05-control.json) and [ranking](../sim/protocols/s06-control.json) fixtures are required. Use explicit null for unavailable evidence as described below. Keep the input, its digest, model and source records, calibration and evaluation protocol with the JSON output. Exit 2 indicates a malformed contract. A scientific abstention exits 0.

## S05 — paired horizon screening

Supply one variable, unit, frame and origin per file. Use increasing elapsed years on the declared coordinate clock. Each horizon must have the same distinct scene IDs and initial observations. Supply truth withheld from model fitting, a simple baseline, a model mean and 95% predictive bounds per scene. Keep evidence, budget and selection identical for all methods. Each row also supplies before, net change and after totals for a conserved inventory in the declared budget unit. The input owner must justify the conservation law and account for transfers, sources and sinks.

Freeze minimum coverage and maximum absolute balance error before scoring. The evaluator computes equal-scene mean squared error for each mean forecast and persistence of the initial observation. It reports the mean paired reduction in squared loss against persistence. A horizon passes only if all of these conditions hold.

- Every row has full evidence. Any null measurement, prediction, bound or budget makes the batch unknown.
- The largest absolute value of after minus before minus net change is within tolerance.
- Empirical coverage of the supplied closed intervals reaches the frozen threshold.
- Model squared loss beats both persistence and the supplied baseline strictly.

The first failed horizon is UNKNOWN. Later horizons remain UNKNOWN even when the supplied predictions improve again. The last passing tested time is null if the first batch fails. A pass refers only to the recorded discrete test horizons and thresholds. Additional uncertainty analysis and independent checks of upstream provenance remain necessary for a scientific forecast. Coverage alone cannot assess interval sharpness.

The two-scene control has mean squared losses 5, 1 and 0.25 for persistence, the simple baseline and the model at year 1. Year 2 fails against persistence. Year 4 stays unknown.

## S06 — matched fingerprint audit

Use the [fingerprint contract](FINGERPRINTS.md) to freeze scope and provenance. The file groups scenarios for the same reference ID and candidate IDs. Supply one scenario per choice of model, prior, selection or calibration. Each profile carries source and method IDs plus the following metadata.

- A scope declares OBS, REF or TRAJ, the coordinate frame, epoch years, support shape and scale in light-years. Shape must identify the length convention, such as sphere-radius. Resolution, selection and completeness IDs must point to fully specified common definitions, including relevant spatial, spectral and temporal resolution. The caller is responsible for their correctness.
- OBS and REF use one epoch. TRAJ requires at least two strictly increasing epochs. Only exact common epoch grids with zero shift are supported. Any trajectory interpretation requires prior S05 evidence. There is no search over alignments.
- Features are ordered by definition ID and unit in the supplied basis. Use an epoch-major vector in that basis, up to 128 components. Supply the profile covariance over the whole vector. Supply each reference-to-candidate cross-covariance explicitly. Use an all-zero matrix only for justified independence.

For a difference vector d, form C = A + B − X − transpose(X). Check the full joint covariance and C with Cholesky factorization. Reject asymmetric marginal covariance or a pivot at most 10⁻¹² of its original diagonal. For C = LLᵀ compute the squared norm of the solution of Ly = d. No inverse or silent projection is used. Missing values or covariance, incompatible supports, or unsupported matrix directions suppress the score and prevent a complete ranking.

Rank in increasing squared distance. Adjacent distances within 10⁻¹² times the larger of one and the larger distance give AMBIGUOUS. A single scenario gives UNTESTED stability. Multiple supplied scenarios must agree on the entire order for STABLE. Report UNSTABLE for changed orders and UNKNOWN when any order is unavailable. Stability describes only the supplied perturbations. It does not establish significance.

With planted IDs, measure recall at K and count decoys among the first K. The shuffle control randomly permutes candidate identity relative to rank 200 times with the supplied seed. Record mean shuffled recall and false-match count. Labels are excluded from distance calculations. Use null planted IDs when no ground truth exists. The fixture ranks A, B and C in both scenarios and recovers A at K = 1. Its synthetic two-light-year radius is independent of SOL-500 and the cube example.
