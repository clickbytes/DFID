#!/bin/sh
# Replay reviewed measurements. Development generates only the S03 training split.
set -eu
cd "$(dirname "$0")"
case "${1-}" in development) mode=development ;; replay) mode=holdout ;; *) echo 'Usage: ./research.sh development|replay NEW_DIRECTORY' >&2; exit 2 ;; esac
out=${2:?Choose a new results directory}
mkdir -p "$(dirname "$out")"
mkdir "$out"
if git rev-parse HEAD > "$out/revision.txt" 2>/dev/null; then
    git status --porcelain --untracked-files=normal > "$out/worktree.txt"
else
    echo 'source archive' > "$out/revision.txt"
fi
local_sdk="$PWD/.dotnet"
if [ -x "$local_sdk/dotnet" ]; then export PATH="$local_sdk:$PATH"; fi
dotnet build -c Release > "$out/build.log"
{ find src -type d \( -name obj -o -name bin \) -prune -o -type f -print0
  printf '%s\0' *.sh dfid report.py *.props *.slnx global.json ../examples/cube-scenario.json
} | sort -z | xargs -0 sha256sum > "$out/source.sha256"
evidence=evidence/2026-12-12
printf './research.sh %s %s\n' "$1" "$out" > "$out/command.txt"
cp -r protocols machines "$out/"
./experiment.sh "$out/pilot" > "$out/pilot.log"
if [ "$mode" = development ]; then
    ./dfid study development protocols/s03-v1.json "$out/development" > "$out/science.json"
else
    mkdir "$out/holdout"
    cp "$evidence/manifest.json" "$evidence/summary.json" "$out/holdout/"
    gzip -dc "$evidence/trials.json.gz" > "$out/holdout/trials.json"
    cp "$evidence/summary.json" "$out/science.json"
fi
./dfid forecast-score protocols/s05-control.json > "$out/forecast.json"
./dfid rank-score protocols/s06-control.json > "$out/rank.json"
./dfid instrument protocols/s04.json "$out/instrument" > "$out/instrument.log"
(cd "$out/instrument" && sha256sum --quiet -c SHA256SUMS)
field() { python3 -c 'import json,sys; print(json.load(open(sys.argv[1]))[sys.argv[2]])' "$out/instrument/settings.json" "$1"; }
./dfid machine trace "$(field side)" "$(field first_seed)" > "$out/trace.json"
./dfid machine placement "$out/trace.json" protocols/placement-v1.json > "$out/placement.json"
./dfid archive audit protocols/archive/lglbs.json protocols/archive/approvals.json > "$out/archive-audit.json"
./dfid archive replay protocols/archive/synthetic.json protocols/archive/approvals.json protocols/archive/synthetic-pairs.json > "$out/archive-control.json"
for device in cpu offload; do
    ./dfid machine replay "$out/trace.json" "machines/bounded-$device.json" > "$out/$device.json"
done
cp "$evidence/calibration.json" "$out/calibration.json"
stream="$out/instrument/stream.json"
./dfid stream "$stream" protocols/m09-v1.json machines/bounded-cpu.json machines/bounded-offload.json > "$out/sweep.json"
./dfid cpu-stream "$stream" protocols/m09-v1.json "$out/calibration.json" > "$out/cpu-stream.json"
python3 report.py "$out" "$mode"
(cd "$out" && find . -type f ! -path './SHA256SUMS' -print0 | sort -z | xargs -0 sha256sum > SHA256SUMS)
