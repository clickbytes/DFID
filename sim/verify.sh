#!/bin/sh
local_sdk="$(dirname "$0")/.dotnet"
if [ -x "$local_sdk/dotnet" ]; then export PATH="$(cd "$local_sdk" && pwd):$PATH"; fi
set -eu
cd "$(dirname "$0")"
dotnet build -c Release
python3 tests/check.py
python3 tests/science.py
python3 tests/instrument.py
python3 tests/machine.py
python3 tests/calibration.py
python3 tests/stream.py
python3 tests/placement.py
python3 tests/archive.py
python3 tests/evaluation.py
python3 tests/evidence.py
dotnet run --project tests/volume/VolumeChecks.csproj -c Release
dotnet run --project tests/Inference -c Release
python3 tests/memory.py
python3 tests/volume_cli.py
python3 tests/volume_matrix.py evidence/volume-v1
python3 -B tests/volume_coverage.py evidence/coverage-v1
python3 tests/volume_placement.py
dotnet run --project tests/Budget -c Release
dotnet run --project tests/Depth -c Release
dotnet run --project tests/Sparse -c Release
python3 tests/volume_tiling.py evidence/tiling-v1/sweep.json
python3 -B tests/depth_budget.py evidence/depth-budget-v1
python3 tests/sparse_cli.py
python3 -B tests/host_tiling.py evidence/host-tiling-v1/capture.json
dotnet run --project tests/Planes -c Release
python3 -B tests/plane_cli.py evidence/planes-v1
python3 -B tests/host_locality.py evidence/host-locality-v1/capture.json
dotnet run --project tests/Global -c Release
python3 -B tests/global_calibration.py evidence/global-calibration-v1
python3 -B tests/plane_memory.py audit evidence/plane-memory-v1/capture.json
python3 tests/comparison.py
dotnet run --project tests/Curve -c Release
python3 -B tests/budget_curve.py evidence/budget-curve-v1
python3 tests/resolution.py
python3 tests/noise.py
python3 tests/overlap.py
python3 tests/stratified_coverage.py
python3 tests/epoch_uncertainty.py
python3 -B tests/cost_frontier.py
python3 tests/scene_transfer.py
