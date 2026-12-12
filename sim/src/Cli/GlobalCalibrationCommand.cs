using DFID.Sim.Application;
using DFID.Sim.Simulation;
using System.Security.Cryptography;
using System.Text;

namespace DFID.Sim.Cli;

internal static class GlobalCalibrationCommand
{
    private const string Digest = "983cb4dada81d566c94af904f3dcf648bde67643b71f8f754fc54054165b193c";

    public static void Run(string source, string destination)
    {
        byte[] raw = File.ReadAllBytes(source);
        if (Convert.ToHexStringLower(SHA256.HashData(raw)) != Digest)
            throw new ArgumentException("Expected the frozen global calibration protocol v1.");
        var protocol = Files.Parse<GlobalProtocol>(raw);
        RunDirectory.Stage(destination, path =>
        {
            var output = new RunDirectory(path);
            var rows = GlobalExposures.Generate(protocol).Select(e => Score(protocol.Side, e)).ToArray();
            var decision = GlobalStudy.Review(protocol, rows);
            output.Save("experiment", new { protocol, protocolSha256 = Digest, provenance = VolumeProvenance.Capture() });
            output.Save("scores", rows);
            output.Save("validation", decision);
            File.WriteAllLines(Path.Combine(path, "REPORT.md"), Report(decision));
            VolumeArtifacts.Seal(path);
        });
        Console.WriteLine(Files.Json(new { directory = destination }));
    }

    private static GlobalCase Score(int side, GlobalExposure e)
    {
        static string Hash(double?[] data) =>
            Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(Files.Json(data))));
        string digest = Hash(e.Readings);
        var estimate = GlobalInference.Infer(side, e.Slabs, e.Readings, e.IndependentSd, e.OffsetSd);
        if (Hash(e.Readings) != digest) throw new InvalidOperationException("Measurement mutation.");
        return new(e.Seed, e.Scene, e.Slabs, e.IndependentSd, e.OffsetSd, e.Truth, digest, estimate);
    }

    private static IEnumerable<string> Report(GlobalDecision decision)
    {
        var screens = new[] { decision.Column, decision.Four };
        yield return "# B6 synthetic calibration diagnostic";
        yield return "";
        yield return $"Joint coverage screen passed = {decision.Passed}.";
        yield return "The target is the volume mean. The direct estimator and confidence limits are unbounded. " +
            "Both methods know the marginal noise. Only the aware method preserves the shared variance.";
        yield return "";
        yield return "| Slabs | Offset | Hits assuming independence | Expected | Hits accounting for covariance | Expected |";
        yield return "|---:|---|---:|---:|---:|---:|";
        foreach (var arm in screens)
        foreach (var (name, s) in new[] { ("None", arm.Control), ("Shared", arm.Challenge) })
            yield return FormattableString.Invariant($"| {arm.Slabs} | {name} | {s.NaiveHits}/{s.Count} ({s.NaiveCoverage:P2}) | {s.ExpectedNaive:P2} | {s.AwareHits}/{s.Count} ({s.AwareCoverage:P2}) | {s.ExpectedAware:P2} |");
        yield return "";
        foreach (var arm in screens)
        {
            var g = arm.CoverageGain;
            yield return FormattableString.Invariant($"- K = {arm.Slabs} paired coverage gain {g.Mean:F4} [{g.Lower95:F4}, {g.Upper95:F4}] at 95%. Screen passed = {arm.Passed}.");
        }
        yield return "";
        yield return "## Exploratory mean errors";
        yield return "";
        yield return "Each entry gives bias and RMSE. The two posterior estimators ignore cross-reading correlation.";
        yield return "";
        yield return "| Slabs | Offset | Direct | Uniform prior | Sparse prior |";
        yield return "|---:|---|---:|---:|---:|";
        static string Pair(GlobalError x) => FormattableString.Invariant($"{x.Bias:F6}, {x.Rmse:F6}");
        foreach (var arm in screens)
        foreach (var (name, s) in new[] { ("None", arm.Control), ("Shared", arm.Challenge) })
            yield return $"| {arm.Slabs} | {name} | {Pair(s.Direct)} | {Pair(s.Uniform)} | {Pair(s.Sparse)} |";
        yield return "";
        yield return "Intervals concern repeated synthetic exposures. No individual depth, astronomical mass, hardware or physical instrument is validated.";
    }
}
