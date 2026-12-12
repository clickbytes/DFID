using DFID.Sim.Application;
using System.Globalization;
using System.Diagnostics;
using static DFID.Sim.Application.VolumeStudy;

namespace DFID.Sim.Cli;

internal static class VolumeMatrix
{
    public static void Execute(string path)
    {
        var output = new RunDirectory(path);
        var cases = new List<VolumeCase>();
        var clocks = new List<TrialTimes>();
        var start = Stopwatch.GetTimestamp();
        foreach (var n in Sizes)
        foreach (var scene in Scenes)
        {
            for (int seed = FirstSeed; seed < FirstSeed + Clusters; seed++)
            foreach (double noise in Noise)
            {
                var options = new VolumeOptions(scene,n,1000,noise,0,"cpu-reference",1,seed,0);
                var run = VolumeExperiment.Run(options);
                cases.Add(new(scene,n,noise,seed,run.Metrics));
                clocks.Add(run.Times);
            }
            Console.Error.WriteLine($"Completed {cases.Count}/1200 pairs.");
        }
        var scienceMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        var decision = VolumeStudy.Review(cases);
        // Trace costs depend on dimensions and device only. Reuse the same result for every
        // scientific pair of that size instead of counting virtual work as host measurements.
        var traces = Sizes.SelectMany(side => VolumeReplay.Names.Select(name => VolumeReplay.Run(side,name))).ToArray();
        var rows = cases.SelectMany((c, i) => traces.Where(t => t.Side == c.Side).Select(t => new
        {
            caseIndex = i, machine = t.Profile.Device.Name, columnVirtualNs = t.Column.ElapsedNs,
            slabsVirtualNs = t.Slabs.ElapsedNs
        })).ToArray();
        output.Save("experiment", new { schema = "dfid-volume-matrix/1", scenes = Scenes,
            sizes = Sizes, noise = Noise, machines = VolumeReplay.Names, firstSeed = FirstSeed, repetitions = Clusters,
            provenance = VolumeProvenance.Capture(), sideLy = 1, distanceLy = 1000, receptionYear = 0, missing = 0, synthetic = true });
        output.Save("machine-trace", new { scope = "illustrative float64 mean projection only",
            traces, memoryControls = Sizes.Select(VolumeExperiment.CacheControl) });
        output.Save("scores", cases);
        output.Save("profiles", rows);
        output.Save("performance", new { scienceMs, scienceScope = "paired loop including progress and GC, excluding trace and exports", stages = VolumeExperiment.ResourceSnapshot(clocks)});
        output.Save("validation", decision);
        var lines = new List<string>
        {
            "# Synthetic depth study", "",
            $"Primary contrast passed = {decision.Passed}. Uniform control = {decision.UniformControl}. " +
            $"Projection control = {decision.ProjectionControl}. All seed gains positive = {decision.PositiveGainInEverySeed}.",
            "", "The table gives equal-weight means of per-scene voxel RMSE for the five structured scenes. " +
            "Confidence intervals resample complete seed clusters. The four-layer input supplies four measurements instead of one.", "",
            "| Noise SD | Column RMSE | Four-slab RMSE | Gain | 95% interval | Column coverage | Four-slab coverage |",
            "|---:|---:|---:|---:|---:|---:|---:|"
        };
        foreach (var s in decision.Structured)
            lines.Add(string.Create(CultureInfo.InvariantCulture,
                $"| {s.Noise:F2} | {s.ColumnRmse:F6} | {s.SlabRmse:F6} | {s.MeanGain:F6} | [{s.Lower95:F6}, {s.Upper95:F6}] | {s.ColumnCoverage:P2} | {s.SlabCoverage:P2} |"));
        lines.AddRange(["", "Positive gain means lower error from the additional depth readings. " +
            "Compare noisy mean coverage with 95%. Zero noise gives point intervals. Noiseless improvement follows from nested least squares and does not identify individual depths. Constant filling is a representative of many possible volumes.",
            "", $"{cases.Count} pairs use ten independent seed clusters. The {rows.Length} profile rows reuse the same data. " +
            "The resource model is uncalibrated. No hardware ranking or astronomical transfer is supported."]);
        File.WriteAllLines(Path.Combine(path,"REPORT.md"),lines);
        VolumeArtifacts.Seal(path);
    }
}
