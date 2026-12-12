# DFID.Sim 0.4.0 preview 2 · Information recovery

Choose detector geometry jointly with exposure and expected scene structure. The tested costs are dimensionless. The pilots establish conditional behavior in the simulator. The physical feasibility gates remain open.

| Pilot | Observation | How to reproduce |
|---|---|---|
| C1 | Refining the output preserved error when the readings stayed fixed. | [Resolution report](SPRINT-V04.md) |
| C2 | Four depth means reduced the set of compatible binary profiles. At 64 depth cells with half occupancy, roughly 2.74 × 10¹⁶ profiles remained per ray. | [Ambiguity report](SPRINT-V04.md#c2--a-constructive-depth-ambiguity) |
| C3 | At fixed field budget, 64² gave more error than 16² at every sampled positive noise level in the paired comparison. | [Noise report](NOISE-RESULTS.md) |
| C4 | Shared calibration narrowed a difference interval when included in the covariance. | [Overlap report](OVERLAP-RESULTS.md) |
| C5 | Under known independent Gaussian noise, the pointwise measurement set passed all 30 supported cells. Both posteriors undercovered at low densities. | [Coverage report](STRATIFIED-COVERAGE-RESULTS.md) |
| C6 | Evolution variance dominated the synthetic tracer interval by 1,000 years. Omitting it reduced coverage to 17.04%. | [Epoch report](EPOCH-UNCERTAINTY-RESULTS.md) |
| C7 | For the original structured scene mix, 16² with four depth averages led at all four sampled field budgets. | [Cost frontier](COST-FRONTIER-RESULTS.md) |
| C8 | The C7 choice passed in four of six family and budget cells. Transverse bands favoured 64² with one column. | [Transfer report](SCENE-TRANSFER-RESULTS.md) |

Use the [console instructions](../sim/README.md) to build the simulator. Run the study commands with new output directories, then use the corresponding audit from each report. The repository verifiers repeat every C-series pilot. The outputs retain the original protocol and build revisions.

## Linux x64 replay with CPU features disabled

The published preview 2 executable replayed all seven commands on the reference host with `DOTNET_EnableHWIntrinsic=0` and `GLIBC_TUNABLES=glibc.cpu.hwcaps=-AVX2,-FMA,-AVX`. Relative to the default run, the largest absolute difference across numerical output fields was 1.11 × 10⁻¹⁶, in the C4 patch means. All integer counts, decisions, witness strings and other nonfloating fields matched. C1–C2 validation and C4 and C6 summaries were byte-identical. The replay used the same physical host and does not qualify performance or portability to other machines.

## Evidence and source provenance

| Pilot | Frozen protocol | Original run build | Evidence and checksums | CLI experiment |
|---|---|---|---|---|
| C1–C2 | [3f64b27](https://github.com/clickbytes/DFID/blob/3f64b27a5370ff3ccea8abda30acad0f5ac6c04e/docs/RESOLUTION-PROTOCOL.md) | [0804bf7](https://github.com/clickbytes/DFID/commit/0804bf7ab1a380309376757fe12c46c5037103a2) | [Archive](../sim/evidence/resolution-v1) | `resolution` |
| C3 | [f3fb6b0](https://github.com/clickbytes/DFID/blob/f3fb6b02a186889068ff2296d4da3f3bb3bda41b/docs/NOISE-PROTOCOL.md) | [670ecc9](https://github.com/clickbytes/DFID/commit/670ecc9d4233fa18b648104ae4073f7b21ecb875) | [Archive](../sim/evidence/noise-v1) | `noise` |
| C4 | [11ae10a](https://github.com/clickbytes/DFID/blob/11ae10a24929b14f211c3407decfb22d69eddea1/docs/OVERLAP-PROTOCOL.md) | [a475928](https://github.com/clickbytes/DFID/commit/a4759288496ce4fdefcb4523bcb27f525f5486ae) | [Archive](../sim/evidence/overlap-v1) | `overlap` |
| C5 | [ebd3599](https://github.com/clickbytes/DFID/blob/ebd35997e469c03b9b409103c087454a680c26cd/docs/STRATIFIED-COVERAGE-PROTOCOL.md) | [ec4ea41](https://github.com/clickbytes/DFID/commit/ec4ea419c42245dfc0a54a9dbf97b18a85dcf9b4) | [Archive](../sim/evidence/stratified-coverage-v1) | `stratified-coverage` |
| C6 | [117b5ae](https://github.com/clickbytes/DFID/blob/117b5ae968da1086b735c18bceac7d2279e716d4/docs/EPOCH-UNCERTAINTY-PROTOCOL.md) | [2f35e5a](https://github.com/clickbytes/DFID/commit/2f35e5abf1806327faf718bb37fd93bb48f87ed2) | [Archive](../sim/evidence/epoch-uncertainty-v1) | `epoch-uncertainty` |
| C7 | [6b70af7](https://github.com/clickbytes/DFID/blob/6b70af745329981d491212ec4f719a9d9531aa66/docs/COST-FRONTIER-PROTOCOL.md) | [f3c0fe5](https://github.com/clickbytes/DFID/commit/f3c0fe51d1b9e402b2ae72c9f29aa9eee0acf69e) | [Archive](../sim/evidence/cost-frontier-v1) | `cost-frontier` |
| C8 | [5cf0da8](https://github.com/clickbytes/DFID/blob/5cf0da889cb4c6e12fb422efba4b1391e70503b7/docs/SCENE-TRANSFER-PROTOCOL.md) | [ccb9f82](https://github.com/clickbytes/DFID/commit/ccb9f82a0f6a322e88ad187b1b2a72b9c6acbd41) | [Archive](../sim/evidence/scene-transfer-v1) | `scene-transfer` |

Each CLI experiment takes `--output NEW_DIRECTORY`. The original archives reflect the build at the time of each pilot. The preview 2 tag bundles the compatible replay commands and tests.

See the [depth channel mixing design](DEPTH-CHANNEL-DESIGN.md) for a quantitative follow-up under the existing synthetic budget model.

The next decision is whether an instrument can obtain the kinds of independent depth measurements assumed here. A follow-up should declare a synthetic measurement operator, vary transverse and depth structure and test held-out scenes at specified budgets. Timeline uncertainty and calibration should remain explicit in any later comparison of environmental fingerprints.

## Full source replay

The [verified source revision](https://github.com/clickbytes/DFID/commit/e5ea4bcaa9f4176f8ab8ad063e2f0c06f5612fd3) passed the full local verification from a clean Git archive with .NET 10 and no optional reference checkouts. The [GitHub Actions run](https://github.com/clickbytes/DFID/actions/runs/48967806902) also passed. Run from the archive root and choose new output directories.

```sh
python3 tools/check_docs.py
python3 tools/check_references.py
./sim/verify.sh
python3 tools/check_depth_channel_design.py --simulate --cli ./sim/dfid
python3 tools/check_fingerprint_covariance.py
./sim/volume.sh runs/volumes
./sim/depth.sh runs/depth
./sim/research.sh development runs/ci
(cd sim/runs/ci && sha256sum --quiet -c SHA256SUMS)
./sim/research.sh replay runs/heldout-session
(cd sim/runs/heldout-session && sha256sum --quiet -c SHA256SUMS)
```

The held-out replay reproduced the archived JSON results for the archive audit, forecast evaluation, ranking and virtual placement. It retained the recorded science, instrument and CPU screen decisions. The archive status remained NO_GO and the placement decision remained WITHHELD. These are regression results based on the [opened evidence archive](../sim/evidence/2026-12-12/REPORT.md). The replay adds no new holdout or hardware measurements.
