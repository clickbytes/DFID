#!/bin/sh
local_sdk="$(dirname "$0")/.dotnet"
if [ -x "$local_sdk/dotnet" ]; then export PATH="$(cd "$local_sdk" && pwd):$PATH"; fi
set -eu
cd "$(dirname "$0")"
out=${1:-runs/pilot}
mkdir -p "$(dirname "$out")"
mkdir "$out"
dotnet --info > "$out/environment.txt"
./dfid geometry --scenario ../examples/cube-scenario.json --format json > "$out/geometry.json"
for mode in image probe; do
  for sheet in near far; do
    d="$out/$mode-$sheet"
    ./dfid observe 64 42 "$sheet" "$mode" "$d"
    ./dfid reconstruct "$d/observation.json" > "$d/estimate.json"
    ./dfid evaluate "$d/truth.json" "$d/estimate.json" > "$d/score.json"
  done
done
cmp "$out/image-near/observation.json" "$out/image-far/observation.json"
for m in cpu gpu local; do
  for method in serial des; do
    ./dfid replay "$out/image-near/trace.json" "machines/$m.json" "$method" > "$out/$m-$method.json"
  done
done
(cd "$out" && find . -type f ! -name SHA256SUMS -print0 | sort -z | xargs -0 sha256sum > SHA256SUMS)
