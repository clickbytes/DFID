#!/bin/sh
# Build the standalone Linux x64 CLI. The first restore may download the runtime pack.
set -eu
cd "$(dirname "$0")"
if [ -x .dotnet/dotnet ]; then export PATH="$PWD/.dotnet:$PATH"; fi
if [ "$#" -ne 1 ]; then echo 'Usage: ./publish-linux.sh NEW_DIRECTORY' >&2; exit 2; fi
out=$1
if [ -e "$out" ] || [ -L "$out" ]; then echo 'Choose a new directory.' >&2; exit 2; fi
parent=$(dirname -- "$out")
mkdir -p -- "$parent"
work=$(mktemp -d -- "$parent/.publish.XXXXXXXX")
trap 'rm -rf -- "$work"' EXIT
destination="$work/DFID"
dotnet publish src/Cli/Cli.csproj -c Release -r linux-x64 --self-contained true \
  --artifacts-path "$work/artifacts" -o "$destination" -m:1
packages=$(dotnet msbuild src/Cli/Cli.csproj -getProperty:NuGetPackageRoot)
runtime=$(python3 -c 'import json,sys
frameworks=json.load(open(sys.argv[1]))["runtimeOptions"]["includedFrameworks"]
print(next(f["version"] for f in frameworks if f["name"]=="Microsoft.NETCore.App"))' "$destination/dfid.runtimeconfig.json")
pack="$packages/microsoft.netcore.app.runtime.linux-x64/$runtime"
mkdir "$destination/runtime-notices"
cp "$pack/LICENSE.TXT" "$pack/THIRD-PARTY-NOTICES.TXT" "$destination/runtime-notices/"
cp -R protocols machines "$destination/"
cp DISTRIBUTION.md "$destination/README.md"
(
    cd "$destination"
    ./dfid --version
    ./dfid experiment allocation 0.05 0.05 0.25 1 > /dev/null
    find . -type f ! -name SHA256SUMS -print0 | LC_ALL=C sort -z | xargs -0 sha256sum > SHA256SUMS
    sha256sum --quiet -c SHA256SUMS
)
mv -T -- "$destination" "$out"
