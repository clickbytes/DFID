# DFID.Sim v0.4 pilot protocol · C1 and C2

Freeze before execution. This deterministic pilot probes information loss under exact block averages. All inputs are synthetic, complete and noiseless. Keep the 0.3.0 reference estimator. No fit, model selection, physical gate, hardware ranking or inference about the present epoch follows from this pilot.

## C1 · Does refining a reconstruction recover detail?

Generate one emission-time density field per existing scene and seed at 64³ in the fictional 1 ly cube centred at 1,000 ly, reception year 0. Use all six VolumeStudy scenes and seeds 81000 through 81007 inclusive. Each seed is a paired case across conditions. Reuse the identical field throughout. Score every reconstruction by voxel RMSE on that field, including the uniform control.

For each of K = 1 and 4 equal depth intervals, compare output sides 16, 32 and 64.

- Fixed detector. Average disjoint cubic blocks down to 16³, project to 16² × K means, infer from readings alone, and repeat the estimated block values onto each output grid.
- Matched detector. Average down to the output side before projection, then use one ray per output pixel. The 16 baseline is shared. These arms spend more readings as the grid grows. No equal-cost claim applies.

Lift each output back to 64³ by cell replication. Aligned cubic bins preserve depth boundaries. Each block mean minimises squared error for its block. Expect unchanged error for fixed data and non-increasing error for nested, finer measurements. Record all 480 distinct rows (48 fields × 2 slab counts × 5 combinations). Require finite RMSE in [0,1], uniform RMSE and fixed-arm changes at most 1e-12, and no matched-arm increase above 1e-12 at either step. Require a strict 16-to-64 decrease above 1e-12 in every structured case at both K values to report consistent benefit. Report failures separately. Summarise by unweighted means across structured cases. No population significance test.

## C2 · How many binary depth profiles share a reading?

Use sides 16, 32 and 64, K = 1 and 4 and occupancies 0, 1/4, 1/2 and 1 in every slab. For one ray, thickness t = side / K and m occupied cells per slab give exactly choose(t,m)^K matching binary strings by independent choice of positions. Store exact decimal counts. Replicate each near-packed and far-packed witness over all rays, project both through the existing volume operator, and compare every reading to the target. Save the two ray profiles and their normalised Hamming distance.

Require 24 rows, exact matches, identical unique witnesses at 0 and 1, and distinct witnesses with count greater than one at both interior occupancies. Four equal slab constraints must strictly reduce the interior count relative to one column. As a sensitivity control, reproject the one-column half-full pair with four slabs. All rays must distinguish them. Cross-check counts independently and enumerate all binary profiles at side 16. Counts apply to one binary ray, without spatial priors. Continuous fields admit other solutions.

## Decisions and follow-up

Retain every result even if a screen fails. Investigate failed controls before interpretation. Archive the protocol revision, code revision, runtime, rows, decisions and hashes. Use these opened cases for regression only. The next study should separate noise, acquisition cost and correlated observations on new scenes. C3–C8 remain open.
