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
