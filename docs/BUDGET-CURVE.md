# B9 · Four-layer resource curve

## Preregistration

At which **sampled** budgets does a four-layer estimate reduce mean voxel RMSE compared with one column at fixed unit budget? B9 extends the B3 read-noise condition under a [frozen protocol](../sim/protocols/budget-curve-v1.json). This explanatory experiment concerns dimensionless synthetic densities at emission in a fictional one-light-year cube. It makes no claim about telescope cost, physical resolution, current conditions, fingerprint matching or estimator adoption. Sparse inference remains experimental.

For each of 40 fresh seed clusters (74000–74039), generate all six 32³ scenes once, with reception year 0 and distance 1000 ly. The structured panel consists of gaussian-cloud, filaments, overlapping-clouds, moving-cloud and multi-component with equal weights. The uniform scene is a separate descriptive control. Collect one K=1 reference at B=1 and nine K=4 measurements per scene, 2,400 rows in total. Keep every seed and cell. Abort on an invalid observation, fit or score.

For ray budget B and K slabs the exposure per reading is t=B/K−0.05. Each reading is the mean density within the slab plus independent Gaussian noise with variance 0.05²(0.75/t+0.25/t²). No missing samples or calibration offset. Use the existing volume generator's separate K streams. Within a seed, reuse standardized noise across budgets and scenes for each K. The four-layer grid is 1, 1.25, 1.5, 87/55, 2, 2.5, 3, 3.5, 4. At 87/55, t=19/55 and the SD of the four-reading average matches that of the reference. At 4 the per-reading SD matches the reference. Equal precision for a ray average need not imply equal voxel error.

Run the bounded uniform prior and the sparse mixture independently on each observed array. Both receive only the array, geometry and reading SD. Broadcast each posterior mean through its slab. For each estimator and cell take the square root of the mean squared error over all 32³ voxels. Subtract the four-layer RMSE from the same estimator's reference RMSE. Report signed paired gains by scene averaged over seeds. Positive gain favors four layers.

## Joint uncertainty and decision

For each of 18 estimator × grid contrasts, average gains across the five structured scenes within each seed, then across seeds to get g. Use the same 4,000 whole-seed bootstrap draws for every contrast. Draw 40 indices with replacement in ascending seed order using the seeded .NET Random(74999) stream and Next(40). For each draw take the maximum of g*−g across all 18 contrasts, where g* is the resampled mean. Set q to the larger of zero and the 95th percentile of these maxima by linear interpolation at zero-based index 0.95 × 3999.

Report g−q as an **approximate one-sided simultaneous 95% lower bound** across the 18 aggregate contrasts. For each estimator report every sampled budget with bound strictly above zero and the smallest such grid value, or null if none qualifies. Allow nonmonotone results. No continuous crossing estimate, extrapolation or selection using point estimates. Individual scenes including the control have no simultaneous guarantee. With 40 clusters the bootstrap is approximate and covers seed variation conditional on this fixed scene panel and synthetic model only.

## Replication and audit

From `sim` with the local .NET SDK on PATH, run the development checks first. These use four development seeds (700–703), a separate bootstrap stream and a constructed two-seed control with an exact joint correction, a tie and a nonmonotone qualifying set.

```sh
dotnet run --project tests/Curve -c Release -- --json | python3 -B tests/budget_curve.py --development
```

For authorized replication use a fresh directory. The CLI accepts only the byte-identical protocol. The offline Python audit accepts a previously captured folder independently of the CLI.

```sh
dotnet run --project src/Cli -c Release -- experiment curve protocols/budget-curve-v1.json runs/curve
python3 -B tests/budget_curve.py runs/curve
```

The archive holds protocol, provenance, arm allocations, observation digests, fitted weights, both voxel RMSEs per cell, joint bounds, decisions and a Markdown summary. The offline audit verifies checksums, exposure arithmetic, all cell keys, paired gains, common bootstrap penalty and sampled-budget decisions. It takes the saved cell scores as inputs. Recovering the observation arrays or independently validating those scores requires replay.
