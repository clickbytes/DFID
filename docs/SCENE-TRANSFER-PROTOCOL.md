# C8 · Detector choice on new synthetic scene families

Freeze before execution. Test the C7 design decision on three fresh static shapes in the same 64³ emission-time grid. Use 16 seed clusters from 130000 through 130015. For each shape, independently draw x, y and z centre offsets uniformly in [−0.08, 0.08] using a role named for the family. Evaluate coordinates at cell centres on [−0.5, 0.5] along each axis and subtract the corresponding offsets.

- Tilted sheet. Density is 0.75 where abs(z − 0.55x + 0.3y) < 0.035, and 0.05 elsewhere.
- Hollow shell. Density is 0.75 where the radius about the displaced centre lies from 0.25 inclusive to 0.31 exclusive, and 0.05 elsewhere.
- Transverse bands. Density is 0.4 + 0.3 cos(2π(11x + 7y)), constant along depth.

Reuse the C7 exact block averages, uniform-prior estimator and Gaussian allocation. Use six designs (16, 32 or 64 detector side with one or four depth averages), reference SD 0.02 and total field budgets 1024 and 8192. Use the same truth and standardised draws within each design across budgets. Archive 576 scores and verify a full replay. For each family and budget compare the frozen recommendation 16² with four slabs against the 16² one-column reference. Require strict positive mean paired gain above 1e-12 in all 16 clusters to call the gain consistent for a cell. Call transfer consistent only if all six cells pass. Report all designs and identify the retrospective minimum as descriptive. Keep all failed cells.

This tests a fixed recommendation on deliberately different synthetic structure. The families are targeted stress tests, with no sampling claim about physical fields. The bands contain transverse detail and no depth contrast. The design decision and its transfer test remain conditional on the synthetic measurement model.
