# Synthetic detector controls for I06 and S04

Run from `sim` using a fresh directory.

```sh
./verify.sh
python3 tests/instrument.py
./dfid instrument protocols/s04.json runs/s04-dev
(cd runs/s04-dev && sha256sum -c SHA256SUMS)
./dfid replay runs/s04-dev/trace.json machines/cpu.json des
```

This command checks how six synthetic instrument effects change the projection of two depth hypotheses. It produces a development workload for [acquisition replay](IMPLEMENTATION-FLOW.md). No held-out or archive data enter the command. S03 qualification and archival transfer remain separate research decisions.

## Protocol v1

The [default settings](../sim/protocols/s04.json) select 16 pairs of static sheets, starting at texture seed 42. Each pair generates two 32³ projections with identical surface brightness at opposite depths. The first-plane probe uses a separate exact sum. Its positive control asks whether that extra information can distinguish the sheets in this limited model. The same noise streams are applied to both projections. This verifies equality of response for equal inputs. It does not simulate two independent exposures of the sky.

Each frame includes an ideal reference, one ablation per effect and a combined exposure. The operator order is fixed.

1. Apply a symmetric five-point PSF. Its centre has weight 1 − `psf_wing_fraction`, with one quarter of the remaining weight at each axial neighbour. Clamp outward coordinates to preserve flux at the boundary.
2. Sum square `bin` × `bin` blocks. Scale brightness by `electrons_per_unit`. Summation retains total expected charge.
3. Draw Poisson counts with the expected charge as mean. Add independent zero-mean Gaussian read noise of standard deviation `read_sd` electrons. Keep negative readouts.
4. Multiply by a known gain in detector counts per electron. Gain varies linearly across pair indices from 1 to `end_gain`. Calibration divides by that gain. The nominal residual instead assumes unit gain to expose sensitivity to drift.
5. Omit individual detector samples independently with probability `missing_fraction`. Null means missing in both raw and calibrated arrays. A recorded zero is valid.

Poisson, read and mask streams use .NET seeded generators with texture seed offsets 1000, 2000 and 3000. The output permutation uses 9000 plus the first seed. This separation is a reproducibility aid. Only provide the selected observation to a blinded consumer, since truth and metadata remain available in the enclosing development directory.

The schema is `dfid-s04/1`. Accept side 4–64, bin 1–4 dividing side, pairs 2–32 and consecutive seeds within 0–99. The wing and missing fractions lie in [0,1]. Charge scale lies in [0.25,4], read deviation in [0.01,100] and final gain in [0.5,2]. The maximum expected charge is 576 electrons per bin. Frame interval must be a positive integer in virtual nanoseconds with a total duration fitting a signed 64-bit integer.

## Frozen development checks

The command evaluates each effect on one member of each pair. The duplicate image is a check on ambiguity. Pixel-level diagnostics test simulated detector noise and provide no sample size for scientific generalization across scenes.

| Quantity | Pass rule |
|---|---|
| Depth controls | Every pair matches in raw and calibrated images, the input projection alone yields UNKNOWN, and the ideal foreground probe identifies both sheets |
| Expected flux before masking | Maximum relative difference from total input charge at most 1e-12 |
| Gain consistency | Maximum absolute difference between raw counts and gain times corrected charge at most 1e-10 |
| Deterministic exposure | At least one valid sample and maximum absolute residual at most 1e-10 electrons |
| Stochastic exposure | At least 1024 valid samples, absolute mean standardized residual at most 0.10 and sample variance in [0.85,1.15] |

The standardized residual is corrected charge minus expected charge divided by predicted standard deviation. Variance equals expected charge for Poisson alone, squared read deviation for read noise alone and their sum in the combined case. The combined gate requires all checks. Insufficient coverage or a failed check produces a report with `quality_passed=false` and exits successfully. Retain the report and exclude its workload from qualified comparisons. Invalid inputs exit 2.

## Handoff artifacts

- `observations/NNN.json` contains calibrated arrays by effect. `raw/` contains detector samples and gain. `probes/` contains the separate foreground measurement. `truth/` contains depth, seed, intrinsic columns and expected charge.
- `report.json` contains diagnostics, runtime and a mapping from zero-based frame IDs to observation files. `settings.json` records the request and `SHA256SUMS` covers every JSON output.
- `stream.json` schema `dfid-s04-stream/1` carries a quality flag, virtual arrival interval and one legacy workload per frame. `trace.json` contains the first workload for standalone replay. The default 32 frames arrive 50000 virtual ns apart. This interval controls host demand only. All traces count the static CPU projection only, excluding instrument response, probe, storage and serialization. Each of 32 tiles reads 4096 bytes, performs 1024 additions and writes 128 bytes.

## Development record, 2026-12-12

The commands above on SDK 10.0.405 and runtime 10.0.16 reproduced the pilot's six timing fixtures and met the development thresholds. The combined response had 3680 valid and 416 missing samples after pair deduplication. Its standardized residual mean was 0.018886 and variance 0.988832. An all-missing setting and an undersized noisy exposure each failed the gate as expected.

| Artifact | SHA-256 |
|---|---|
| Protocol file | `9d1ae5a2c382d68e2727e8c3e5bf43ab99ee62c8b6778bc8c64b7a66855af340` |
| Stream | `4b1fdce4fa324c56f3312e33741e96fa0423fd5bd81171340930c2cac31f21e7` |
| Report | `4e8aa65c531731a5d441d60ffd5f4c81470eeeb6789260684d7c30938f201cbc` |

These controls use exact gain knowledge, paired synthetic noise and a simple two-depth model. The next integration decision is whether the timing model qualifies for M09 replay. A passing response check alone cannot justify a hardware ranking.
