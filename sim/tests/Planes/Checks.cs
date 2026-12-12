using System.Globalization;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using DFID.Sim.Simulation;
using static DFID.Sim.Simulation.VolumeGenerator;

static void Require(bool ok, string detail)
{
    if (!ok) throw new InvalidOperationException(detail);
}

static void Invalid(Action operation)
{
    try { operation(); }
    catch (ArgumentException) { return; }
    throw new InvalidOperationException("Accepted invalid plane request.");
}

static void Hash(IncrementalHash hash, double[] data) =>
    hash.AppendData(MemoryMarshal.AsBytes(data.AsSpan()));

static void Compare(string[] row, int first, double[] actual, string key)
{
    for (int i = 0; i < actual.Length; i++)
    {
        double expected = double.Parse(row[first+i], CultureInfo.InvariantCulture);
        double tolerance = 2e-14 + 2e-13 * Math.Abs(expected);
        Require(double.IsFinite(actual[i]) && Math.Abs(actual[i] - expected) <= tolerance,
            $"Historical numeric mismatch for {key}, item {i}: expected {expected:R}, got {actual[i]:R}");
    }
}

static void CheckHistoricalOutput(int side, string scene, int year, string densitySha, string measurementSha,
    Queue<string> numeric, bool strict)
{
    using var fields = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
    using var readings = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
    int area = side * side;
    var buffer = new double[area];
    for (int seed = 700; seed <= 709; seed++)
    {
        string key = FormattableString.Invariant($"{side} {scene} {year} {seed}");
        string[] row = numeric.Dequeue().Split(' ');
        Require(row.Length == 35 && string.Join(" ", row.Take(4)) == key, $"Wrong numeric record for {key}");
        var planes = VolumePlanes.Create(scene, side, seed, 1000, year);
        var dense = Generate(scene, side, seed, 1000, year);
        Compare(row, 4, NumericReference.Describe(dense, side), key);
        var one = new double[area];
        var four = new double[area * 4];
        for (int z = 0; z < side; z++)
        {
            planes.Fill(z, buffer);
            if (strict) Hash(fields, buffer);
            Require(MemoryMarshal.AsBytes(buffer.AsSpan()).SequenceEqual(
                MemoryMarshal.AsBytes(dense.AsSpan(z*area, area))), $"Plane and dense fields differ for {key}");
            int offset = (z / (side/4)) * area;
            for (int i = 0; i < area; i++)
            {
                one[i] += buffer[i];
                four[offset+i] += buffer[i];
            }
        }
        foreach (int k in new[] {1, 4})
        {
            var means = k == 1 ? one : four;
            for (int i = 0; i < means.Length; i++) means[i] /= side/k;
            var obs = ReadMeans(means, side, k, seed, 0.05, 0.2);
            var baseline = Observe(dense, side, k, seed, 0.05, 0.2);
            for (int i = 0; i < obs.Length; i++)
                if (obs[i].HasValue != baseline[i].HasValue ||
                    BitConverter.DoubleToInt64Bits(obs[i].GetValueOrDefault()) !=
                    BitConverter.DoubleToInt64Bits(baseline[i].GetValueOrDefault()))
                    throw new InvalidOperationException($"Noise replay differs for {key} K={k} at {i}");
            int start = k == 1 ? 11 : 23;
            Require(row[start] == NumericReference.Mask(obs), $"Historical mask mismatch for {key} K={k}");
            Compare(row, start+1, NumericReference.Observations(obs, means, side), $"{key} K={k}");
            if (strict) Hash(readings, obs.Select(x => x ?? double.NegativeInfinity).ToArray());
        }
    }
    if (!strict) return;
    Require(Convert.ToHexStringLower(fields.GetHashAndReset()) == densitySha,
        $"Historical field mismatch for {side} {scene} at {year}");
    Require(Convert.ToHexStringLower(readings.GetHashAndReset()) == measurementSha,
        $"Historical reading mismatch for {side} {scene} at {year}");
}

static string[] Fixture(string name, string digest)
{
    byte[] data = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, name));
    Require(Convert.ToHexStringLower(SHA256.HashData(data)) == digest, $"Changed reference {name}");
    return System.Text.Encoding.UTF8.GetString(data).Split('\n', StringSplitOptions.RemoveEmptyEntries);
}

Require(args is [] or ["--strict-hashes"], "Expected no arguments or --strict-hashes.");
bool strict = args.Length == 1;
if (strict) Require(BitConverter.IsLittleEndian, "Historical archive is little-endian.");
var numeric = new Queue<string>(Fixture("dense-numeric-v1.txt",
    "7ad87b604c740b0ae24bb4f90a14af7048c095e38b88c6f0064ed742f45f7dad"));
foreach (var entry in Fixture("dense-v1.sha256",
    "7a942e122bc1771c63cef2a9ec505194299fa3e4a59c9fc0a78dc159db2e8b0b"))
{
    var f = entry.Split(' ');
    CheckHistoricalOutput(int.Parse(f[0]), f[1], int.Parse(f[2]), f[3], f[4], numeric, strict);
}
Require(numeric.Count == 0, "Unused numeric records.");
Console.WriteLine("PASS 280 historical numeric fields, 560 readings, exact masks and same-host bit parity");
Console.WriteLine(strict ? "PASS strict historical field and reading hashes" :
    "SKIP strict historical hashes (opt in with --strict-hashes)");

// The 256³ address space is only sampled through single planes.
const int n = 256, pixels = n*n;
var scratch = new double[pixels+2];
var saved = new double[pixels];
foreach (var scenario in new[] { "uniform", "gaussian-cloud", "moving-cloud", "filaments",
                                "overlapping-clouds", "multi-component" })
{
    long before = GC.GetAllocatedBytesForCurrentThread();
    var planes = VolumePlanes.Create(scenario, n, 700, 1000, 0);
    planes.Fill(127, saved);
    Array.Fill(scratch, double.NaN);
    var plane = scratch.AsSpan(1, pixels);
    foreach (int z in new[] {255, 0, 128, 127}) planes.Fill(z, plane);
    long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
    Require(allocated < 5L*pixels*sizeof(double), "Unexpected scratch allocation for 256 grid");
    Require(plane.SequenceEqual(saved) && saved.All(x => x is >= 0 and <= 1), "Out-of-order plane mismatch");
    Require(double.IsNaN(scratch[0]) && double.IsNaN(scratch[^1]), "Overwrote neighboring memory");
    Parallel.For(0, 3, _ =>
    {
        var other = new double[pixels];
        planes.Fill(127, other);
        Require(other.SequenceEqual(saved), "Concurrent plane mismatch");
    });
}

foreach (int k in new[] {1, 4})
{
    var means = new double[pixels*k];
    Require(ReadMeans(means, n, k, 700, 0, 0).All(x => x == 0), "Known zero lost");
    Require(ReadMeans(means, n, k, 700, 0.2, 1).All(x => x == null), "Masked exposure lost");
    Require(means.All(x => x == 0), "Modified caller means");
}

var example = VolumePlanes.Create("uniform", n, 700, 1000, 0);
Invalid(() => example.Fill(-1, saved));
Invalid(() => example.Fill(n, saved));
Invalid(() => example.Fill(1, scratch));
Invalid(() => example.Fill(1, []));
Invalid(() => VolumePlanes.Create("other", n, 700, 1000, 0));
Invalid(() => VolumePlanes.Create("uniform", n, 700, 0.5, 0));
Invalid(() => VolumePlanes.Create("uniform", n, 700, double.PositiveInfinity, 0));
Invalid(() => VolumePlanes.Create("uniform", n, 700, 1000, double.NaN));
Invalid(() => VolumePlanes.Create("uniform", 512, 700, 1000, 0));
Invalid(() => Generate("uniform", n, 700, 1000, 0));
Invalid(() => Components(n, 700));
Invalid(() => Observe([], n, 1, 700, 0, 0));
Invalid(() => ReadMeans(saved, n, 4, 700, 0, 0));
Invalid(() => ReadMeans(saved, n, 2, 700, 0, 0));
Invalid(() => ReadMeans(saved, n, 1, 700, double.NaN, 0));
Invalid(() => ReadMeans(saved, n, 1, 700, 0, double.PositiveInfinity));
foreach (double bad in new[] {-1, 1.01, double.PositiveInfinity, double.NaN})
{
    saved[^1] = bad;
    Invalid(() => ReadMeans(saved, n, 1, 700, 0, 1));
}
Console.WriteLine("PASS random access to bounded 256 planes and input checks");
