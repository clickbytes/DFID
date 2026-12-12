using DFID.Sim.Application;
using DFID.Sim.Simulation;
using System.Buffers.Binary;
using System.Diagnostics;
using System.Security.Cryptography;

namespace DFID.Sim.Cli;

internal sealed record PlaneSettings(string Schema, int Side, string[] Scenes, int Seed, double DistanceLy,
    double ReceptionYear, double ReferenceSd, double SetupPerReading, double ReadVarianceFraction, double BudgetPerRay)
{
    internal void Validate()
    {
        if (Schema != "dfid-planes/1" || Side is not (16 or 32 or 64 or 128 or 256) ||
            Scenes is not { Length: > 0 } || Scenes.Distinct().Count() != Scenes.Length ||
            Scenes.Any(name => !VolumeStudy.Scenes.Contains(name)) ||
            !(DistanceLy > .5 && double.IsFinite(ReceptionYear - DistanceLy)))
            throw new ArgumentException("Expected supported plane geometry and distinct synthetic scenes.");
    }
}

internal sealed record PlaneArm(string ObservationSha256, double Weight, int Iterations, PlaneResult Result);
internal sealed record PlaneRow(string Scene, string DensitySha256, string ReplaySha256, PlaneArm Column, PlaneArm Four);
internal sealed record PlaneTimes(string Scene, long ProjectionBytes, double ProjectionMs, long InferenceBytes, double InferenceMs, double ValidationMs);

internal static class PlaneCommand
{
    internal static void Run(string source, string destination)
    {
        byte[] raw = File.ReadAllBytes(source);
        RunDirectory.Stage(destination, folder =>
        {
            Export(raw, folder);
            VolumeArtifacts.Seal(folder);
        });
        Console.WriteLine(Files.Json(new { directory = destination }));
    }

    internal static void Export(byte[] raw, string folder)
    {
        var p = Files.Parse<PlaneSettings>(raw);
        p.Validate();
        var budget = new ObservationBudget(p.ReferenceSd, p.SetupPerReading, p.ReadVarianceFraction);
        var column = budget.Allocate(1, p.BudgetPerRay);
        var four = budget.Allocate(4, p.BudgetPerRay);
        if (column.NoiseSd is < .025 or > .25 || four.NoiseSd is < .025 or > .25)
            throw new ArgumentException("Choose a budget giving both reading SDs in [0.025,0.25].");
        var output = new RunDirectory(folder);
        var results = new List<PlaneRow>();
        var times = new List<PlaneTimes>();
        foreach (string scene in p.Scenes)
        {
            var (row, timing) = Measure(p, scene, column, four);
            results.Add(row);
            times.Add(timing);
        }
        long denseBytes = 8L * p.Side * p.Side * p.Side;
        bool? allocationPassed = p.Side == 256 ? times.All(t => t.ProjectionBytes < denseBytes/4) : null;
        bool identitiesPassed = results.All(r => r.DensitySha256 == r.ReplaySha256 &&
            r.Four.Result.OracleMse <= r.Column.Result.OracleMse + 1e-10);
        bool passed = identitiesPassed && allocationPassed != false;
        using var process = Process.GetCurrentProcess();
        output.Save("performance", new
        {
            peakBytes = process.PeakWorkingSet64, scenes = times, denseBytes,
            scope = "host peak through scene evaluation. Projection bytes count current thread allocations from source setup to noiseless means including density hash. Inference includes observations, hashes, posterior and mean scoring. Validation includes replay and voxel scoring."
        });
        output.Save("experiment", new { protocol = p, protocolSha256 = Convert.ToHexStringLower(SHA256.HashData(raw)),
            provenance = VolumeProvenance.Capture(), column, four });
        output.Save("scores", results);
        output.Save("validation", new { identitiesPassed, allocationPassed, passed });
        File.WriteAllLines(Path.Combine(folder, "REPORT.md"), PlaneReport.Lines(p, results, times, passed));
    }

    private sealed record Channel(string Digest, double Weight, int Iterations, PlaneAudit Audit)
    {
        public PlaneArm Finish() => new(Digest, Weight, Iterations, Audit.Finish());
    }

    private static string Digest(double?[] observed)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> block = stackalloc byte[4096];
        int used = 0;
        foreach (var sample in observed)
        {
            BinaryPrimitives.WriteDoubleLittleEndian(block[used..], sample ?? throw new ArgumentException("Missing sample."));
            used += sizeof(double);
            if (used == block.Length)
            {
                hash.AppendData(block);
                used = 0;
            }
        }
        hash.AppendData(block[..used]);
        return Convert.ToHexStringLower(hash.GetHashAndReset());
    }

    private static (PlaneRow, PlaneTimes) Measure(PlaneSettings p, string scene,
        BudgetAllocation column, BudgetAllocation four)
    {
        int n = p.Side;
        long allocated = GC.GetAllocatedBytesForCurrentThread();
        var timer = Stopwatch.StartNew();
        var generator = VolumePlanes.Create(scene, n, p.Seed, p.DistanceLy, p.ReceptionYear);
        var projected = PlaneProjection.Project(n, generator);
        double projectionMs = timer.Elapsed.TotalMilliseconds;
        long projectionBytes = GC.GetAllocatedBytesForCurrentThread() - allocated;
        timer.Restart();
        allocated = GC.GetAllocatedBytesForCurrentThread();
        Channel Infer(double[] means, BudgetAllocation a)
        {
            double sd = a.NoiseSd;
            int k = a.Slabs;
            var observed = VolumeGenerator.ReadMeans(means, n, k, p.Seed, sd, 0);
            var fit = new PlaneEstimates(n, k, observed, sd);
            return new(Digest(observed), fit.Weight, fit.Iterations, new(means, fit));
        }
        var a = Infer(projected.Columns, column);
        var b = Infer(projected.Slabs, four);
        long inferenceBytes = GC.GetAllocatedBytesForCurrentThread() - allocated;
        double inferenceMs = timer.Elapsed.TotalMilliseconds;
        timer.Restart();
        string replay = PlaneProjection.Visit(n, generator, (z, plane) =>
        {
            a.Audit.Add(z, plane);
            b.Audit.Add(z, plane);
        });
        var row = new PlaneRow(scene, projected.DensitySha256, replay, a.Finish(), b.Finish());
        return (row, new(scene, projectionBytes, projectionMs, inferenceBytes, inferenceMs, timer.Elapsed.TotalMilliseconds));
    }
}
