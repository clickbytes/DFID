#!/bin/sh
# Launch a new local experiment from an already verified Release build.
set -eu
cd "$(dirname "$0")"
case "${1-}" in development|holdout) mode=$1 ;; *) echo 'Usage: ./research.sh development|holdout NEW_DIRECTORY' >&2; exit 2 ;; esac
out=${2:?Choose a new results directory}
mkdir -p "$(dirname "$out")"
mkdir "$out"
git rev-parse HEAD > "$out/revision.txt" 2>/dev/null || echo 'source archive' > "$out/revision.txt"
printf './research.sh %s %s\n' "$mode" "$out" > "$out/command.txt"
cp -r protocols machines "$out/"
./experiment.sh "$out/pilot" > "$out/pilot.log"
./dfid study "$mode" protocols/s03-v1.json "$out/$mode" > "$out/science.json"
./dfid instrument protocols/s04.json "$out/instrument" > "$out/instrument.log"
./dfid machine trace 32 42 > "$out/trace.json"
for device in cpu offload; do
    ./dfid machine replay "$out/trace.json" "machines/bounded-$device.json" > "$out/$device.json"
done
DOTNET_TieredCompilation=0 ./dfid calibrate protocols/m06-v1.json > "$out/calibration.json"
stream="$out/instrument/stream.json"
./dfid stream "$stream" protocols/m09-v1.json machines/bounded-cpu.json machines/bounded-offload.json > "$out/sweep.json"
./dfid cpu-stream "$stream" protocols/m09-v1.json "$out/calibration.json" > "$out/cpu-stream.json"
python3 report.py "$out" "$mode"
(cd "$out" && find . -type f ! -path './SHA256SUMS' -print0 | sort -z | xargs -0 sha256sum > SHA256SUMS)
