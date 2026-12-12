// Standalone .NET 10 development audit for docs/COUNT-SAMPLING.md.
// Run at the repository root. No evaluation labels or scheduler training data.
using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Globalization;
using System.Diagnostics;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
const int Trials = 10_000, StreamSize = Trials * 8;
const string Expected = "0ea3a4a653824bf60046779f54a72d4285d374cbdb55f42d77d379c4a2e040b7";
var clock = Stopwatch.StartNew();
CheckAggregation();
Check(!Decide(0, 48) && !Decide(47, 0) && Decide(48, 0) && Decide(49, 0), "signed boundary");
var summary = File.ReadAllLines("docs/evidence/F053.txt");
using var fixture = new GZipStream(File.OpenRead("docs/evidence/F053.bin.gz"), CompressionMode.Decompress);
byte[] expected = new byte[8 * StreamSize];
fixture.ReadExactly(expected);
Check(fixture.ReadByte() == -1 && Hex(SHA256.HashData(expected)) == Expected, "reference fixture");
Check(summary.Length == 20, "reference summary");
var records = new byte[expected.Length];

foreach (bool reverse in new[] { false, true })
{
    Array.Fill(records, (byte)0xff);
    Parallel.For(0, 8, i =>
    {
        int stream = reverse ? 7-i : i;
        int cell = stream / 2;
        bool target = stream % 2 == 0;
        var path = target ? "target" : "reference";
        int label = 150000 + stream;
        var key = SHA256.HashData(Encoding.UTF8.GetBytes($"dfid-v05/1|{cell}|{path}|{label}"));
        var part = records.AsSpan(stream * StreamSize, StreamSize);
        var first = Generate(key, part, cell == 1 && target, cell == 3 || (cell == 2 && target), reverse);
        var digest = Hex(SHA256.HashData(part));
        Check($"{label} {first} {digest}" == summary[cell * 5 + 2 * (stream % 2)], $"stream {stream}");
        Check(part.SequenceEqual(expected.AsSpan(stream * StreamSize, StreamSize)), $"records {stream}");
    });

    for (int cell = 0; cell < 4; cell++)
    {
        int hits = 0, onBoundary = 0;
        for (int trial = 0; trial < Trials; trial++)
        {
            int offset = 2 * cell * StreamSize + 8 * trial + 6;
            int target = Read(records, offset), reference = Read(records, offset + StreamSize);
            bool actual = Decide(target, reference);
            bool oracle = Read(expected, offset) >= Read(expected, offset + StreamSize) + 48;
            Check(actual == oracle, $"decision {cell}/{trial}");
            if (actual) hits++;
            if (target == reference + 48) onBoundary++;
        }
        Check(summary[cell * 5 + 4].StartsWith($"{cell} {hits} True ", StringComparison.Ordinal), "tally");
        Console.WriteLine($"reverse={reverse} cell={cell} hits={hits} at48={onBoundary}");
    }
    Console.WriteLine($"records={Hex(SHA256.HashData(records))} elapsed={clock.Elapsed.TotalSeconds:F2}s");
}

static string Generate(byte[] key, Span<byte> part, bool contrast, bool shifted, bool reverse)
{
    Span<byte> input = stackalloc byte[40], output = stackalloc byte[32];
    key.CopyTo(input);
    int split = contrast ? 11 : 12;
    ulong left = shifted ? 1657866223850866UL : 1429039484972163UL;
    ulong right = shifted ? 7785228011691088UL : 7578159769768829UL;
    string first = "";
    int batch = reverse ? 37 : 128;
    for (int start = 0; start < Trials; start += batch)
    for (int j = start; j < Math.Min(Trials, start + batch); j++)
    {
        int trial = reverse ? Trials - 1 - j : j;
        ushort bg = 0, a = 0, b = 0, positive = 0;
        for (int l = 0; l < 400; l++)
        {
            int block = 400 * trial + (reverse ? 399 - l : l);
            BinaryPrimitives.WriteUInt64LittleEndian(input[32..], (ulong)block);
            SHA256.HashData(input, output);
            if (block == 0) first = Hex(output);
            for (int k = 0; k < 4; k++)
            {
                int word = reverse ? 3 - k : k;
                ulong w = BinaryPrimitives.ReadUInt64LittleEndian(output[(word * 8)..]);
                int category = (int)(w & 15);
                ulong cutoff;
                if (category < 8) { bg++; cutoff = 1UL << 52; }
                else if (category < split) { a++; cutoff = left; }
                else { b++; cutoff = right; }
                if ((w >> 11) < cutoff) positive++;
            }
        }
        Check(bg + a + b == 1600 && positive <= 1600, "row bounds");
        var row = part[(trial * 8)..];
        BinaryPrimitives.WriteUInt16LittleEndian(row, bg);
        BinaryPrimitives.WriteUInt16LittleEndian(row[2..], a);
        BinaryPrimitives.WriteUInt16LittleEndian(row[4..], b);
        BinaryPrimitives.WriteUInt16LittleEndian(row[6..], positive);
    }
    return first;
}

static int Read(byte[] data, int index) => BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(index));
static string Hex(ReadOnlySpan<byte> data) => Convert.ToHexStringLower(data);
static bool Decide(int target, int reference) => target - reference >= 48;
static void Check(bool ok, string description)
{
    if (!ok) throw new InvalidDataException(description);
}

static void CheckAggregation()
{
    static (double? Integrated, double? Mean, string Support) Compute(params (double Flux, double C, string Id)[] rows)
    {
        if (rows.Any(r => !double.IsFinite(r.Flux) || r.Flux < 0 || !double.IsFinite(r.C) || Math.Abs(r.C) > 1))
            throw new ArgumentOutOfRangeException(nameof(rows));
        double sum = rows.Sum(r => r.Flux);
        var support = string.Join(",", rows.Select(r => r.Id));
        return sum == 0 ? (null, null, support)
            : (rows.Sum(r => r.Flux * r.C) / sum, rows.Average(r => r.C), support);
    }

    var both = Compute((9, .2, "one"), (1, -.6, "two"));
    Check(Math.Abs(both.Integrated!.Value - .12) <= 1e-12 && Math.Abs(both.Mean!.Value + .20) <= 1e-12,
        "aggregation");
    Check(Compute((9, .2, "one")).Support != both.Support, "missing region");
    Check(Compute((0, .2, "one")).Integrated == null, "zero flux");
    foreach (var row in new[] { (-1d, .2, "one"), (1d, 1.1, "two"), (1d, -1.1, "two") })
    {
        try { Compute(row); }
        catch (ArgumentOutOfRangeException) { continue; }
        throw new InvalidDataException("invalid region accepted");
    }
}
