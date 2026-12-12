#!/bin/sh
# Repeat the opened v0.3 synthetic studies. CPU and memory evidence stays archived.
set -eu
cd "$(dirname "$0")"
if [ "$#" -ne 1 ]; then echo "Usage: ./depth.sh NEW_DIRECTORY" >&2; exit 2; fi
out=$1
mkdir -p -- "$(dirname -- "$out")"
mkdir -- "$out"
export PYTHONDONTWRITEBYTECODE=1
./dfid experiment budget protocols/depth-budget-v1.json "$out/budget"
python3 tests/depth_budget.py "$out/budget"
./dfid experiment global protocols/global-calibration-v1.json "$out/global"
python3 tests/global_calibration.py "$out/global"
./dfid experiment planes protocols/planes-v1.json "$out/planes"
python3 tests/plane_cli.py "$out/planes"
./dfid experiment curve protocols/budget-curve-v1.json "$out/curve"
python3 tests/budget_curve.py "$out/curve"
./dfid experiment tiling protocols/placement-v1.json > "$out/tiling.json"
cmp evidence/tiling-v1/sweep.json "$out/tiling.json"
for study in budget global planes curve; do
    (cd "$out/$study" && sha256sum --quiet -c SHA256SUMS)
    cat "$out/$study/REPORT.md"
done
(
    cd "$out"
    sha256sum budget/SHA256SUMS global/SHA256SUMS planes/SHA256SUMS curve/SHA256SUMS tiling.json > SHA256SUMS
    sha256sum --quiet -c SHA256SUMS
)
