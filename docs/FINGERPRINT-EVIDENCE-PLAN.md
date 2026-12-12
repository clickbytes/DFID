# From synthetic pilots to a matched fingerprint comparison

DFID compares galactic environments on declared support, at matched resolution and with explicit uncertainty. Use the existing [fingerprint contract](FINGERPRINTS.md) and [S06 CLI audit](EVALUATION.md). The C1–C8 demonstrations supply controls for the comparison pipeline. They use dimensionless truth fields and do not supply astronomical feature values.

| Pilot evidence | Control for a future fingerprint comparison |
|---|---|
| C1–C2 · Grid refinement preserved error at fixed data. Different depth profiles matched identical readings. | Match on observational support and effective resolution. Record an unavailable depth-derived feature as missing when it remains unresolved. |
| C3, C7, C8 · Detector ranking depended on allocated exposure and scene structure. | Freeze the spatial and spectral selection, noise model and feature basis. Choose an observation plan on development data and evaluate it on independent candidate supports. |
| C4 · Shared calibration changed the interval for a difference. | Record covariance between reference and candidate features when they share calibration or observations. Require a supported covariance before assigning a distance. |
| C5 · The pointwise measurement set passed all supported synthetic cells. Posterior intervals undercovered at low density. | Test coverage on matched controls by tracer and support. Track joint coverage separately. |
| C6 · The specified evolution variance dominated the long-horizon tracer interval. | Start with OBS. For REF and TRAJ require a declared target epoch and independently checked evolution model within the tested horizon. |

## Before a spectral feature enters the ranking

The [one-feature control](SPECTRAL-RANK-CONTROL.md) tests the missing step between a spectrum and a feature table. A measured right fraction can be compared on matched observational support. Using it to rank intrinsic source mixtures needs evidence that the instrument distinguishes the relevant contrasts. F059 gives the same count law for opposite winners. Leave the intrinsic rank unknown in that case.

For a proposed synthetic comparison, carry the calibrated feature interval, support, calibration IDs and covariance into the [S06 audit](EVALUATION.md). Perturb the allowed shifts, source shares and common calibration together. If supported interpretations exchange the winner, report the ambiguity and the measurement that could resolve it. A stable ranking of supplied point values cannot establish that the source features were recoverable. The one-feature control uses a known template and does not exercise the full S06 scorer.

## Input checklist for an OBS dry run

1. Name the reference and candidate supports in the same frame and length convention. GERG defines SOL-500 as a sphere of radius 500 ly. Its approximate 81 arcsecond angular diameter at the working M31 distance describes the footprint. Line-of-sight depth requires its own evidence. The 1 ly simulator cube is an independent teaching example.
2. Select one measured tracer or a small shared feature basis. Record units, beam, bandpass, exposure, selection and completeness. Match observable definitions before calculating any score.
3. Record source and method IDs, masks and feature covariance. Match resolution using the upstream observation operator where available. Record how common calibration contributes to cross-covariance.
4. Freeze candidate IDs and perturbations before inspecting ranks. Run the existing S06 auditor on the prepared table and retain any reason for abstention. For a known-label synthetic fixture, include decoys and report retrieval separately from rank stability.
5. Declare an OBS result as OBS. For a separate physical study obtain approval for the data, tracers, provenance and calibration. Follow the [archive contract](ARCHIVE.md) for admission and use [GERG and other upstream interfaces](DEPENDENCIES.md) for existing data and methods.

The current [synthetic ranking fixture](../sim/protocols/s06-control.json) exercises the console audit. The [research programme](RESEARCH-PROGRAMME.md) lists the evidence steps. This handoff describes how to prepare inputs and evaluate results, without selecting real candidates or closing the optional research gates.

## Existing synthetic dry run

From a built checkout, run the OBS fixture and its negative controls.

```sh
./sim/dfid rank-score sim/protocols/s06-control.json
python3 sim/tests/evaluation.py
```

The two toy scenarios both ranked A, B and C in that order. The planted candidate A had recall at 1 of 1 in both scenarios, compared with shuffled recall of 0.34 over 200 permutations. A different resolution, selection, epoch or support invalidates the affected comparison. The tests also check that a null feature, missing cross-covariance and singular covariance suppress the affected score. Changes to values that reverse the order or produce a tie produce instability or ambiguity. These are control outcomes for the software contract. They provide no estimate of ranking reliability on real regions.

### Sensitivity to shared calibration

A second synthetic control holds every feature value, support and marginal covariance fixed. It varies only the reference-to-A cross-covariance, set to a scalar ρ times the common marginal matrix. B and C retain zero cross-covariance. The difference covariance for A is 2(1 − ρ) times the marginal matrix, giving squared distance (8/15)/(1 − ρ) while the model remains nonsingular. B and C retain squared distances 32/15 and 128/15.

| Shared weight ρ | A squared distance | S06 scenario outcome |
|---:|---:|---|
| 0 | 0.5333 | A, B, C |
| 0.50 | 1.0667 | A, B, C |
| 0.75 | 2.1333 | Ambiguous tie |
| 0.90 | 5.3333 | B, A, C |
| 1 | Unavailable | Unknown, singular covariance |

Run `python3 tools/check_fingerprint_covariance.py` from the built checkout. The pooled ranking is unstable across the three supported, untied scenarios. Including the singular scenario produces an unknown overall result. The control demonstrates why assigning cross-covariance by default can change a scientific decision. The trial weights are illustrative.
