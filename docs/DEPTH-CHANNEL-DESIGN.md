# Sensitivity to mixing between synthetic depth channels

The C1–C8 pilots use independent depth averages as a measurement assumption. The existing [S04 detector study](INSTRUMENT.md) operates on a column image. Its blur, binning, noise and masks can modify that image, and its separate ideal probe supplies the depth information in the positive control. A future study can test the loss of depth contrast under a declared mixing operator before considering any physical implementation.

## Analytical design check

Let x contain four true slab means and let P replace each coordinate by their average. The mean reading is (1 − a)x + aPx, where a ranges from 0 to 1. Add independent Gaussian readout errors with the per-reading SD s from the [C7 model](COST-FRONTIER-PROTOCOL.md). The common mean direction has gain 1. The three contrast directions have gain 1 − a. At a = 1 the operator has rank one. Equal column means then give identical reading distributions.

For a comparison fixed in advance, the difference between two channel readings has mean (1 − a) times the true slab contrast and SD sqrt(2)s. At a < 1 an unbiased contrast estimate divides the observed difference by 1 − a, amplifying noise by the same factor. For a prespecified one-sided test of zero contrast at level 0.05, 80% Gaussian power requires a true contrast of at least (z₀.₉₅ + z₀.₈₀)sqrt(2)s/(1 − a). A value above 1 lies outside the support of a difference of two bounded slab means. This power calculation applies to one comparison whose direction was fixed before observing the data.

Use reference SD 0.02, setup 0.05 per reading and read fraction 0.25. For detector side n and total field budget B, each of the four readings gets exposure t = (B/n² − 0.20)/4 and s = 0.02 sqrt(0.75/t + 0.25/t²).

| Field budget | Detector side | Exposure per reading | Minimum contrast at a = 0 | At a = 0.5 | At a = 0.75 | At a = 0.9 |
|---:|---:|---:|---:|---:|---:|---:|
| 1024 | 16 | 0.9500 | 0.0726 | 0.1453 | 0.2905 | 0.7263 |
| 1024 | 32 | 0.2000 | 0.2224 | 0.4448 | 0.8896 | 2.2240 |
| 1024 | 64 | 0.0125 | 2.8654 | 5.7308 | 11.4615 | 28.6539 |
| 8192 | 16 | 7.9500 | 0.0220 | 0.0441 | 0.0882 | 0.2205 |
| 8192 | 32 | 1.9500 | 0.0472 | 0.0944 | 0.1888 | 0.4720 |
| 8192 | 64 | 0.4500 | 0.1198 | 0.2396 | 0.4792 | 1.1979 |

![Minimum depth contrast curves by field budget, with infeasible contrasts shaded](figures/depth-channel-power.svg)

Regenerate the figure with `python3 -B tools/plot_depth_channel_design.py` using Matplotlib. The table above provides the sampled values.

Recompute the table from the checkout root with `python3 tools/check_depth_channel_design.py`. The check also evaluates power at each displayed design before rounding.

The table shows why retaining rank alone is an insufficient design criterion. The contrast can be identifiable in the mean operator while the fixed exposure provides little power. The equal-readout assumption also differs from the Poisson and gain model in S04. These values are analytical sensitivities for a hypothetical operator.

## Budget required for a specified contrast

For a target contrast c and mixing a below 1, use desired readout SD s = (1 − a)c / (sqrt(2)(z₀.₉₅ + z₀.₈₀)). Substituting into the noise model gives the quadratic t² − 0.75rt − 0.25r = 0 with r = (0.02/s)². Take its positive root and multiply exposure plus setup by the number of readings, 4n². These field budgets give 80% power for the same prespecified comparison.

| True contrast | Mixing | Budget for 16² | Budget for 32² | Budget for 64² |
|---:|---:|---:|---:|---:|
| 0.25 | 0 | 228.79 | 915.17 | 3660.66 |
| 0.25 | 0.5 | 485.41 | 1941.66 | 7766.62 |
| 0.25 | 0.75 | 1291.29 | 5165.17 | 20660.68 |
| 0.25 | 0.9 | 6452.96 | 25811.82 | 103247.30 |
| 0.5 | 0 | 131.21 | 524.85 | 2099.40 |
| 0.5 | 0.5 | 228.79 | 915.17 | 3660.66 |
| 0.5 | 0.75 | 485.41 | 1941.66 | 7766.62 |
| 0.5 | 0.9 | 1857.71 | 7430.86 | 29723.43 |

At full mixing the required budget is unbounded because mean contrast is zero. For 0.25 contrast at 50% mixing, moving from 16² to 64² multiplies the required field budget by 16. The per-reading precision is held fixed in this inverse calculation. With a built checkout, run `python3 tools/check_depth_channel_design.py --cli ./sim/dfid` to cross-check the derived exposure against the existing CLI.

## Numerical check of the operator

Run `python3 tools/check_depth_channel_design.py --simulate` to apply the mixing operator to two opposite half-full profiles and simulate the prespecified contrast test. At full mixing both profiles give four exact means of 0.5. At zero mixing both input profiles are preserved.

The simulation uses 50,000 fixed-seed Gaussian noise pairs reused across 30 conditions. For each of the 24 table entries, it tests the contrast required for 80% power, capped at the largest feasible contrast of 1. Six full-mixing controls use contrast 1. The largest absolute deviation from analytic power was 0.00307, within the numerical check tolerance of 0.01. Eighteen table entries reached the 80% target within the allowed contrast range. Reusing draws makes the checks paired across conditions. This is a numerical verification of the Gaussian calculation and operator endpoints.

## Proposed validation sequence

The [follow-up pilot plan](DEPTH-CHANNEL-PILOT-PLAN.md) specifies how to reuse the current simulator and which controls to freeze.

1. Reproduce C7 at a = 0 and use the exact ambiguous C2 pair as the rank-one control at a = 1.
2. Keep the existing one-column and four-channel exposure accounting. Declare any selection or calibration exposure in the budget.
3. Score height and transverse detail on new held-out fields with independently varied contrast. Pass only channel readings and declared calibration to inference.
4. Report per-scene RMSE, contrast coverage, abstentions and costs. Preserve covariance when calibration is estimated or channels share readout errors.
5. Freeze the implementation and evaluation protocol separately before opening any new holdout. The physical mapping from an instrument to these channels remains a separate research decision.
