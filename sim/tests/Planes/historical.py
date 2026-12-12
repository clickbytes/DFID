"""Emit a comparison file from the frozen original dense generator on stdout."""
from hashlib import sha256
from pathlib import Path
import subprocess
import sys
import tempfile

ROOT = Path(__file__).resolve().parent
SIM = ROOT.parents[1]
SDK = SIM/'.dotnet/dotnet'
PROJECT = """<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <OutputType>Exe</OutputType>
  </PropertyGroup>
</Project>"""
PROGRAM = """using System.Globalization;
using static DFID.Sim.Simulation.VolumeGenerator;
using static NumericReference;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
foreach (string line in File.ReadLines("dense-v1.sha256"))
{
    string[] f = line.Split(' ');
    int n = int.Parse(f[0]), year = int.Parse(f[2]);
    for (int seed = 700; seed <= 709; seed++)
    {
        var density = Generate(f[1], n, seed, 1000, year);
        Console.Write($"{n} {f[1]} {year} {seed} {string.Join(' ', Describe(density,n))}");
        foreach (int k in new[] {1,4})
        {
            var clean = Observe(density,n,k,seed,0,0).Select(x => x!.Value).ToArray();
            var obs = Observe(density,n,k,seed,0.05,0.2);
            Console.Write($" {Mask(obs)} {string.Join(' ', Observations(obs,clean,n))}");
        }
        Console.WriteLine();
    }
}"""
FILES = {
    'VolumeGenerator.cs': '79be3db2e3b52153094e06237a7342122e39a4ba65e3de826ba62c56bf6b3c92',
    'VolumeStream.cs': 'b3c2286030221e5812a0b4a56a215f676b3484144efc093a5299b905b5407758',
    'dense-v1.sha256': '7a942e122bc1771c63cef2a9ec505194299fa3e4a59c9fc0a78dc159db2e8b0b',
}

with tempfile.TemporaryDirectory() as work:
    dest = Path(work)
    for name, digest in FILES.items():
        data = (subprocess.check_output(['git', 'show', '5d8b8bf:sim/src/Simulation/'+name], cwd=ROOT)
                if name.endswith('.cs') else (ROOT/name).read_bytes())
        if sha256(data).hexdigest() != digest:
            raise ValueError(f'Unexpected historical input {name}')
        (dest/name).write_bytes(data)
    (dest/'NumericReference.cs').write_bytes((ROOT/'NumericReference.cs').read_bytes())
    (dest/'global.json').write_bytes((SIM/'global.json').read_bytes())
    (dest/'Historical.csproj').write_text(PROJECT)
    (dest/'Program.cs').write_text(PROGRAM)
    dotnet = SDK if SDK.is_file() else 'dotnet'
    subprocess.run([dotnet, 'build', '-c', 'Release'], cwd=work, stdout=sys.stderr, check=True)
    subprocess.run([dotnet, 'bin/Release/net10.0/Historical.dll'], cwd=work, check=True)
