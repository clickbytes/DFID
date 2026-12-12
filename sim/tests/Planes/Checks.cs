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

static void CheckHistoricalOutput(int side, string scene, int year, string densitySha, string measurementSha)
{
    using var fields = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
    using var readings = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
    int area = side * side;
    var buffer = new double[area];
    for (int seed = 700; seed <= 709; seed++)
    {
        var planes = VolumePlanes.Create(scene, side, seed, 1000, year);
        var dense = seed == 700 ? Generate(scene, side, seed, 1000, year) : null;
        var one = new double[area];
        var four = new double[area * 4];
        for (int z = 0; z < side; z++)
        {
            planes.Fill(z, buffer);
            Hash(fields, buffer);
            if (dense != null)
                Require(MemoryMarshal.AsBytes(buffer.AsSpan()).SequenceEqual(
                    MemoryMarshal.AsBytes(dense.AsSpan(z*area, area))), "Plane and dense fields differ");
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
            if (dense != null)
                Require(obs.SequenceEqual(Observe(dense, side, k, seed, 0.05, 0.2)), "Noise replay differs");
            // Canonical sentinel for missing samples. Valid readouts are finite.
            Hash(readings, obs.Select(x => x ?? double.NegativeInfinity).ToArray());
        }
    }
    Require(Convert.ToHexStringLower(fields.GetHashAndReset()) == densitySha,
        $"Historical field mismatch for {side} {scene} at {year}");
    Require(Convert.ToHexStringLower(readings.GetHashAndReset()) == measurementSha,
        $"Historical reading mismatch for {side} {scene} at {year}");
}

Require(BitConverter.IsLittleEndian, "Historical archive is little-endian.");
var fixture = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "dense-v1.sha256"));
Require(Convert.ToHexStringLower(SHA256.HashData(fixture)) ==
    "7a942e122bc1771c63cef2a9ec505194299fa3e4a59c9fc0a78dc159db2e8b0b", "Changed dense reference");
foreach (var entry in System.Text.Encoding.UTF8.GetString(fixture).Split('\n', StringSplitOptions.RemoveEmptyEntries))
{
    var f = entry.Split(' ');
    CheckHistoricalOutput(int.Parse(f[0]), f[1], int.Parse(f[2]), f[3], f[4]);
}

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
Console.WriteLine("PASS 280 dense fingerprints, 560 projection controls and random access to bounded 256 planes");
