#!/bin/sh
# Regenerate the opened synthetic protocols after a Release build.
set -eu
cd "$(dirname "$0")"
if [ "$#" -ne 1 ]; then echo "Usage: ./volume.sh NEW_DIRECTORY" >&2; exit 2; fi
out=$1
mkdir -p -- "$(dirname -- "$out")"
mkdir -- "$out"
./dfid experiment matrix --output "$out/matrix"
python3 tests/volume_matrix.py "$out/matrix"
./dfid experiment coverage protocols/volume-coverage-v1.json "$out/coverage"
python3 -B tests/volume_coverage.py "$out/coverage"
./dfid experiment placement protocols/placement-v1.json > "$out/projection.json"
cmp evidence/placement-v1/projection.json "$out/projection.json"
for study in matrix coverage; do
    (cd "$out/$study" && sha256sum --quiet -c SHA256SUMS)
    cat "$out/$study/REPORT.md"
done
