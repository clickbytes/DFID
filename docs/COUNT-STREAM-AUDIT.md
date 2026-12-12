# Do adjacent generator seeds separate the eight streams?

## Diagnostic protocol

The [count replication](SPECTRAL-COUNT-PROTOCOL.md) assigns a distinct integer to each aperture in each cell. The [S04 regression](INSTRUMENT.md) showed why additive seed offsets deserve a check. Test only development labels 150000–150007 in the declared cell order. Keep the evaluation labels unopened. This is a standalone generator diagnostic. It does not sample the spectral experiment or change the CLI.

Compare two ways of seeding eight separate instances of System.Random. Use the label directly, then use an S04-style SHA-256 mapping of the cell index, aperture name and label. Reject duplicate derived seeds. For each of six consecutive triples, record how often the first 10000 simultaneous Next() outputs satisfy

    x[i] − 2 x[i+1] + x[i+2] = 0 modulo 2147483647.

For independent uniform integers in that range, fixing two terms determines the third. The expected number across 60000 checks is about 0.000028. The chance of at least one match is no larger than that expectation, even though tests overlap. Flag any match for review. A clean result checks one particular dependency and cannot prove independence.

## A stronger control

Direct seeds matched in every position. Mapped seeds gave no matches under the original diagnostic. As a follow-up check whether outputs lie on a line **as a function of the actual seed** modulo M = 2147483647. For three seeds a,b,c and corresponding outputs x,y,z, count

    (y−x)(c−a) − (z−x)(b−a) = 0 modulo M.

Since M is prime and the checked seeds are distinct modulo M, two outputs again determine the third. The expected count under independent uniform output is unchanged. This check arose after seeing the simple diagnostic. Treat it as exploratory. The signed 64-bit products and subtraction fit because 2(M−1)² is below the positive signed limit.

For comparison use the complete 32-byte stream key as a prefix to an unsigned 64-bit little-endian counter starting at zero. Take SHA-256 of those 40 bytes. Mask the first little-endian word to 31 bits and skip M to retain the same integer range as Next(). The mapped seeds serve only as coordinates for the second diagnostic in this arm. Apply both checks to all three designs.

## Results

**F051 · Development diagnostic.** Each entry counts simultaneous matches across six triples of 10000 outputs on .NET 10.0.16. Both checks use the same draws.

| Generator input | Equal spacing check | Seed dependent check |
|---|---:|---:|
| Adjacent integers directly into System.Random | 60000 | 60000 |
| SHA-256 reduced to an integer for System.Random | 0 | 571 |
| SHA-256 applied to stream key and counter | 0 | 0 |

An independent reconstruction used arbitrary-precision modular interpolation and reproduced each triple's keyed result (89, 89, 108, 107, 89, 89). The last such coincidence occurred within the first 390 draws. This makes a check of the stream prefix useful even if aggregate diagnostics look clean.

Do not use the first two designs for the proposed independent streams without resolving this structure. The counter design is a candidate for a development check. This audit detects dependence in synchronous triples. It does not show that a two-aperture detection rate is biased, that the historical S04 results change, or that a generator passing these two checks is independent.

A [binary control](STREAM-BIN-CONTROL.md) tests whether the relation survives a threshold applied to each draw.

## Reproduce

The experiment started at 27f9379. For the report and fixture use 328e860 or later. From the repository root use the SDK selected by the simulator (10.0.405 here). Save the following standalone diagnostic as `comparison.cs` in a fresh directory under `sim/runs`. Alternatively run the extraction command below from a checkout containing this document. The [recorded output](evidence/F051.txt) contains the runtime followed by the seeds or seed coordinates, first output per stream and both six-element hit counts for each arm in table order. The combined run took about 2.3 s including compilation.

```sh
set -e
cd sim
mkdir -p runs
d=$(mktemp -d runs/stream-audit.XXXXXX)
sed -n '/^```csharp$/,/^```$/p' ../docs/COUNT-STREAM-AUDIT.md | sed '1d;$d' >"$d/comparison.cs"
sdk=dotnet
if [ -x .dotnet/dotnet ]; then sdk=.dotnet/dotnet; fi
"$sdk" run --file "$d/comparison.cs" --configuration Release >"$d/log"
diff -u ../docs/evidence/F051.txt "$d/log"
```

```csharp
using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

Console.WriteLine(Environment.Version);
foreach (string mode in new[] { "direct", "mapped", "counter" })
{
    var keys = new byte[8][];
    var streams = new Random[8];
    var seeds = new int[8];
    for (int i = 0; i < streams.Length; i++)
    {
        int input = 150000 + i;
        string path = (i % 2 == 0) ? "target" : "reference";
        string key = FormattableString.Invariant($"dfid-v05/1|{i / 2}|{path}|{input}");
        byte[] digest = SHA256.HashData(Encoding.UTF8.GetBytes(key));
        keys[i] = digest;
        seeds[i] = mode != "direct" ? BinaryPrimitives.ReadInt32LittleEndian(digest) & int.MaxValue : input;
        streams[i] = new Random(seeds[i]);
    }
    Console.WriteLine(string.Join(" ", seeds));
    if (seeds.Distinct().Count() != 8) throw new Exception("Seed collision");
    var hits = new int[6];
    var weighted = new int[6];
    var x = new long[8];
    var counters = new ulong[8];
    var buffer = new byte[40];
    for (int j = 0; j < 10000; j++)
    {
        for (int i = 0; i < 8; i++)
        {
            if (mode != "counter") x[i] = streams[i].Next();
            else
            {
                keys[i].CopyTo(buffer, 0);
                do
                {
                    BinaryPrimitives.WriteUInt64LittleEndian(buffer.AsSpan(32), counters[i]++);
                    var hash = SHA256.HashData(buffer);
                    x[i] = BinaryPrimitives.ReadInt32LittleEndian(hash) & int.MaxValue;
                } while (x[i] == int.MaxValue);
            }
        }
        if (j == 0) Console.WriteLine(string.Join(" ", x));
        for (int i = 0; i < 6; i++)
        {
            if ((x[i] - 2*x[i+1] + x[i+2]) % int.MaxValue == 0) hits[i]++;
            long det = (x[i+1]-x[i])*(seeds[i+2]-seeds[i])
                     - (x[i+2]-x[i])*(seeds[i+1]-seeds[i]);
            if (det % int.MaxValue == 0) weighted[i]++;
        }
    }
    Console.WriteLine(string.Join(" ", hits));
    Console.WriteLine(string.Join(" ", weighted));
}
```
