#!/bin/sh
local_sdk="$(dirname "$0")/.dotnet"
if [ -x "$local_sdk/dotnet" ]; then export PATH="$(cd "$local_sdk" && pwd):$PATH"; fi
set -eu
cd "$(dirname "$0")"
dotnet build -c Release
python3 tests/check.py
