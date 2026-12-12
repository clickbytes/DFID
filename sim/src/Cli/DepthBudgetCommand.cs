using DFID.Sim.Application;
using DFID.Sim.Simulation;
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace DFID.Sim.Cli;

internal static class DepthBudgetCommand
{
    private const string Digest = "fa364bfa69798f095323d691f6c396a83cd208cf5f76c1d15d63ab14af75e47d";
    private sealed record Plan(string Name, BudgetAllocation Column, BudgetAllocation Four, double RequiredFourBudget);

    private static Plan Allocate(double referenceSd, DepthCondition c)
    {
        var budget = new ObservationBudget(referenceSd, c.Setup, c.ReadFraction);
        var column = budget.Allocate(1, c.OneBudget);
        return new(c.Name, column, budget.Allocate(4, c.FourBudget), budget.RequiredBudget(4, column.NoiseSd));
    }

    public static void Preview(string reference, string setup, string readFraction, string budget)
    {
        static double Parse(string s) => double.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture);
        var design = new DepthCondition("custom", Parse(setup), Parse(readFraction), Parse(budget), Parse(budget));
        Console.WriteLine(Files.Json(Allocate(Parse(reference), design)));
    }

    public static void Run(string source, string destination)
    {
        byte[] raw = File.ReadAllBytes(source);
        if (Convert.ToHexStringLower(SHA256.HashData(raw)) != Digest)
            throw new ArgumentException("Expected the frozen depth-budget v1 protocol.");
        var p = Files.Parse<DepthProtocol>(raw);
        RunDirectory.Stage(destination, folder => Execute(p, folder));
        Console.WriteLine(Files.Json(new { directory = destination }));
    }

    private static void Execute(DepthProtocol p, string path)
    {
        var output = new RunDirectory(path);
        var allocations = p.Conditions.Select(c => Allocate(p.ReferenceSd, c)).ToArray();
        var rows = new List<DepthCase>();
        var timer = Stopwatch.StartNew();
        var baselineTime = new Stopwatch();
        var sparseTime = new Stopwatch();
        foreach (int seed in Enumerable.Range(p.FirstSeed, p.Count))
        {
            foreach (string scene in p.Scenes)
            {
                var truth = VolumeGenerator.Generate(scene, p.Side, seed, p.DistanceLy, p.ReceptionYear);
                foreach (var plan in allocations)
                {
                    Measure(plan.Name, plan.Column);
                    Measure(plan.Name, plan.Four);
                }

                void Measure(string name, BudgetAllocation arm)
                {
                    int k = arm.Slabs;
                    double sd = arm.NoiseSd;
                    var observed = VolumeGenerator.Observe(truth, p.Side, k, seed, sd, 0);
                    static string Hash(double?[] values) =>
                        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(Files.Json(values))));
                    var hash = Hash(observed);
                    baselineTime.Start();
                    var baseline = VolumeInference.Infer(p.Side, k, observed, sd);
                    baselineTime.Stop();
                    if (Hash(observed) != hash) throw new InvalidOperationException("Baseline changed observations.");
                    sparseTime.Start();
                    var fit = SparseInference.Infer(p.Side, k, observed, sd);
                    sparseTime.Stop();
                    if (Hash(observed) != hash) throw new InvalidOperationException("Sparse fit changed observations.");
                    rows.Add(new(seed, scene, name, k, sd, hash,
                        fit.Weight ?? throw new InvalidOperationException("Missing fit."), fit.Iterations,
                        DepthScore.Evaluate(p.Side, k, truth, baseline),
                        DepthScore.Evaluate(p.Side, k, truth, fit.Estimate)));
                }
            }
            Console.Error.WriteLine($"Completed {rows.Count} paired estimator cells.");
        }
        timer.Stop();
        var decision = DepthStudy.Review(p, rows.ToArray());
        using var process = Process.GetCurrentProcess();
        output.Save("performance", new
        {
            loopMs = timer.Elapsed.TotalMilliseconds, baselineMs = baselineTime.Elapsed.TotalMilliseconds,
            sparseMs = sparseTime.Elapsed.TotalMilliseconds, peakBytes = process.PeakWorkingSet64,
            scope = "host loop includes hashing, JIT, progress and GC, excludes review and export. Peak through review. Fixed estimator order."
        });
        output.Save("experiment", new { protocol = p, protocolSha256 = Digest, provenance = VolumeProvenance.Capture(), allocations });
        output.Save("scores", rows);
        output.Save("validation", decision);
        File.WriteAllLines(Path.Combine(path, "REPORT.md"), DepthReport.Lines(decision));
        VolumeArtifacts.Seal(path);
    }
}
