using DFID.Sim.Machine;
using static DFID.Sim.Cli.Files;

namespace DFID.Sim.Cli;

// Parse only the recorded inputs to the decision. Recompute the screen from raw samples.
internal static class MeasuredStream
{
    private record KernelEvidence(CalibrationProtocol Protocol, string Schedule, string? Tiering,
        Prediction[] Training, Prediction[] Holdout, bool Qualified)
    {
        [System.Text.Json.Serialization.JsonExtensionData]
        public Dictionary<string, System.Text.Json.JsonElement>? Metadata { get; set; }
    }

    private static KernelRun[] Recover(Prediction[]? rows, int[] expected)
    {
        if (rows is null || rows.Length != expected.Length)
            throw new ArgumentException("Incomplete M06 measurements.");
        Samples Check(Samples? sample)
        {
            if (sample?.Ns is not { Length: 41 } || sample.Ns.Any(x => !double.IsFinite(x) || x < 1 || x > 1e12))
                throw new ArgumentException("Invalid M06 samples.");
            return Samples.From(sample.Ns);
        }
        return rows.Select((row, i) =>
        {
            if (row?.Run is not KernelRun r || r.Side != expected[i] ||
                r.Batch != (65536 + r.Voxels - 1) / r.Voxels)
                throw new ArgumentException("Unexpected side or batch.");
            return new KernelRun(r.Side, r.Batch, Check(r.Copy), Check(r.Addition), Check(r.Projection));
        }).ToArray();
    }

    public static object Assess(string path, FrameStream stream, Dictionary<string, CapturePolicy> policies)
    {
        var raw = File.ReadAllBytes(path);
        string digest = Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(raw));
        var evidence = Parse<KernelEvidence>(raw);
        if (evidence.Protocol is not
            { Schema: "dfid-m06/1", Training: [16, 32, 64, 128], Holdout: [48, 96], Seed: 42, Warmup: 12,
                Repetitions: 41, MaxMedianAbsolutePercentageError: 20 } ||
            evidence.Schedule != "sequential-column-v1" || evidence.Tiering != "0")
            throw new ArgumentException("Expected frozen sequential M06 v1 settings with tiering disabled.");

        var train = Recover(evidence.Training, evidence.Protocol.Training);
        var cost = SequentialCost.Fit(train);
        var holdout = Recover(evidence.Holdout, evidence.Protocol.Holdout).Select(cost.Predict).ToArray();
        bool passed = !SequentialCost.Reversed(holdout) && holdout.All(x => x.MedianAbsolutePercentageError <= 20);
        if (passed != evidence.Qualified) throw new ArgumentException("M06 decision disagrees with raw samples.");
        // Only reviewed data qualify as recorded evidence. Other captures are exploratory.
        bool reviewed = digest == "ea6122bf2b1490f3526d726c0ded7527648099266002f2d6d9511b7efab1e7e9";
        var match = train.Concat(holdout.Select(p => p.Run)).SingleOrDefault(r => r.Side == stream.Frames[0].Tiles);
        string? reason = !stream.QualityPassed ? "instrument controls failed" : !passed ? "M06 screen failed" :
            match is null ? "no same-size CPU measurements" : null;
        if (reason != null || match == null) return new { status = "WITHHELD", reason };

        var projection = match.Projection;
        var times = new Dictionary<string, double> { ["p10"] = projection.P10, ["median"] = projection.Median,
            ["p90"] = projection.P90, ["model"] = cost.Predict(match).ProjectedNs };
        return new
        {
            status = reviewed ? "CPU_KERNEL_ONLY" : "EXPLORATORY", calibrationSha256 = digest, scope = "one sequential projection engine with hypothetical storage",
            scenarios = times.ToDictionary(t => t.Key, t => new
            {
                serviceNs = (long)Math.Ceiling(t.Value),
                runs = policies.ToDictionary(p => p.Key, p => Acquisition.Run(stream, p.Value, (long)Math.Ceiling(t.Value)))
            })
        };
    }
}
