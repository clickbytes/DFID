# Do binary outcomes inherit the generator dependence?

## Exploratory protocol

Use the same [F051 development prefixes](COUNT-STREAM-AUDIT.md) and three generator choices. For each of 10000 aligned positions, map each of eight raw values x to the left when 2x < M and to the right otherwise, M = 2147483647. This is a simplified balanced-bin diagnostic on already inspected streams. No evaluation labels are used.

Count right outcomes per stream, agreements in the four designated target/reference pairs and positions where **all eight** streams choose the same side. Under independent draws the right probability is p = (M−1)/(2M). Expected pair agreement is p² + (1−p)² and eight-way agreement is p⁸ + (1−p)⁸. Compare all 39 counts with two-sided binomial prediction intervals allocating 0.01/78 to each tail. Flag excursions. This exploratory screen was designed after observing F051 and has no confirmatory interpretation.

## Results

**F052 · Diagnostic on development draws.** The individual right counts and pair agreements all fall in the inclusive band 4817–5183. For agreement across eight independent streams, the expected count is 78.125 and the inclusive band is 48–112.

| Method | Range of eight right counts | Range of four pair agreements | All eight agree |
|---|---:|---:|---:|
| Direct adjacent seeds | 4947–5053 | 4956–5001 | **768** |
| Mapped seeds | 4883–5055 | 4948–5056 | 73 |
| Full stream key and counter | 4923–5093 | 4938–5048 | 91 |

An independent Python reconstruction reproduced all three unanimous counts. A check confined to each stream and each designated pair would have missed the direct-seed failure. Pairwise agreement only checks a particular two-variable summary. It cannot certify independence across all eight variables. The mapped seeds pass the binary screen but failed the F051 modular screen. This check uses the same prefixes at a single threshold. It cannot establish the rejection frequencies for a complete spectral experiment.

### Why agreement can rise

For intuition, start with a uniform point U and an independent uniform step V on a unit circle. Positions U + iV modulo one are pairwise independent for distinct integer indices, yet the entire sequence follows a rigid rule. To keep eight points in the same half, represent the step in [−0.5,0.5). For a specified half the allowed length of starting positions is max(0, 0.5 − 7|V|). Integrating over steps and doubling for the two halves gives 1/14, compared with 1/128 for independent choices. F051 found exact modular progressions in the direct draws. The continuous illustration explains the direction of the effect without assuming the real generator draws independent uniform starting points and steps.

## Replay

The experiment started at 328e860. Use e2de6c3 or later for the report and fixture. From the repository root use the F051 SDK and runtime. The [reference output](evidence/F052.txt) lists the generator coordinates, right counts, pair agreements and eight-way count per arm. Runtime was about 2.3 s including compilation. The prediction limits use SciPy 1.15.3.

```sh
set -e
cd sim
mkdir -p runs
d=$(mktemp -d runs/binary-audit.XXXXXX)
sed -n '/^```csharp$/,/^```$/p' ../docs/STREAM-BIN-CONTROL.md | sed '1d;$d' >"$d/binary.cs"
sdk=dotnet
if [ -x .dotnet/dotnet ]; then sdk=.dotnet/dotnet; fi
"$sdk" run --file "$d/binary.cs" --configuration Release >"$d/log"
diff -u ../docs/evidence/F052.txt "$d/log"
python3 - <<'PY'
from scipy.stats import binom
p=(2**31-2)/(2*(2**31-1))
for q in (p,p**2+(1-p)**2,p**8+(1-p)**8):
    print(10000*q,binom.ppf([.01/78,1-.01/78],10000,q))
PY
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
    int unanimous = 0;
    var pair = new int[4];
    var right = new int[8];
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
        int sum=0;
        for (int i=0;i<8;i++)
        {
            int side = 2*x[i] < int.MaxValue ? 0 : 1;
            sum += side;
            right[i] += side;
            if ((i & 1)==1 && side == (2*x[i-1] < int.MaxValue ? 0 : 1))
                pair[i/2]++;
        }
        if (sum==0 || sum==8) unanimous++;
    }
    Console.WriteLine(string.Join(" ",right));
    Console.WriteLine(string.Join(" ",pair));
    Console.WriteLine(unanimous);
}
```
