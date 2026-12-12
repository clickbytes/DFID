# C8 · Detector choice depends on scene structure

The C7 recommendation passed the paired gain screen in four of six new family and budget combinations. The tilted sheet and hollow shell benefited from four slabs at both budgets. The transverse bands failed at both budgets. They have spatial variation across the image and constant density along each ray.

The [frozen protocol](SCENE-TRANSFER-PROTOCOL.md) compared six designs on 16 seeds per family at two field budgets. Each cell below shows mean voxel RMSE over the seeds. Gain compares 16² with four slabs against 16² with one column at the same budget. Positive means a lower error with four slabs.

| Budget | Family | 16², 1 | 16², 4 | 32², 1 | 32², 4 | 64², 1 | 64², 4 | Gain | Positive seeds |
|---:|---|---:|---:|---:|---:|---:|---:|---:|---:|
| 1024 | tilted-sheet | 0.178962 | 0.161438 | 0.179914 | 0.168374 | 0.185624 | 0.406864 | +0.017524 | 16/16 |
| 1024 | hollow-shell | 0.152495 | 0.133035 | 0.152046 | 0.137002 | 0.159145 | 0.405721 | +0.019460 | 16/16 |
| 1024 | transverse-bands | 0.202948 | 0.203781 | 0.126812 | 0.139592 | 0.060853 | 0.227060 | -0.000833 | 0/16 |
| 8192 | tilted-sheet | 0.178752 | 0.160429 | 0.178831 | 0.160541 | 0.179145 | 0.162227 | +0.018323 | 16/16 |
| 8192 | hollow-shell | 0.152249 | 0.131837 | 0.150950 | 0.127774 | 0.150823 | 0.128130 | +0.020412 | 16/16 |
| 8192 | transverse-bands | 0.202763 | 0.202835 | 0.125262 | 0.125817 | 0.013427 | 0.033903 | -0.000072 | 0/16 |

Among the sampled designs, 64² with one column had the smallest error on the bands at both budgets. For the shell at 8192, 32² with four slabs had the smallest mean error. For the other three sheet and shell cases, 16² with four slabs had the smallest mean. Those rankings use the same cases for selection and scoring. The family-specific outcomes motivate testing transverse detail and depth contrast independently when choosing how to allocate exposure. The targeted families provide no population estimate.

The [archive](../sim/evidence/scene-transfer-v1) preserves all 576 scores. Use a built checkout and a fresh output directory.

```sh
./sim/dfid experiment scene-transfer --output sim/runs/transfer
(cd sim/runs/transfer && sha256sum --quiet -c SHA256SUMS)
python3 sim/tests/scene_transfer.py
python3 sim/tests/scene_transfer.py --table
```
