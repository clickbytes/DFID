using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using DFID.Sim.Application;
using DFID.Sim.Simulation;

namespace DFID.Sim.Cli;

internal static class BudgetCurveCommand
{
    private const string Digest = "07d0a9d6290fdbf4a8977260d174155c4806b876384540aa60e038682464864e";

    public static void Run(string source, string destination)
    {
        byte[] raw = File.ReadAllBytes(source);
        if (Convert.ToHexStringLower(SHA256.HashData(raw)) != Digest)
            throw new ArgumentException("Expected the frozen budget-curve v1 protocol.");
        var protocol = Files.Parse<BudgetCurveProtocol>(raw);
        RunDirectory.Stage(destination, path =>
        {
            static string Hash(double?[] values) =>
                Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(Files.Json(values))));
            var rows = BudgetCurveCases.Generate(protocol, Hash).ToArray();
            var result = BudgetCurveStudy.Review(protocol, rows);
            var output = new RunDirectory(path);
            output.Save("experiment", new { protocol, protocolSha256 = Digest, provenance = VolumeProvenance.Capture(),
                allocations = protocol.Allocations() });
            output.Save("scores", rows);
            output.Save("validation", result);
            File.WriteAllLines(Path.Combine(path, "REPORT.md"), Report(result));
            VolumeArtifacts.Seal(path);
        });
        Console.WriteLine(Files.Json(new { directory = destination }));
    }

    private static IEnumerable<string> Report(BudgetCurveResult result)
    {
        static string Number(double x) => x.ToString("0.######", CultureInfo.InvariantCulture);
        yield return "# B9 · Four-layer resource curve";
        yield return "";
        yield return "Positive gains favor four layers over one column at unit budget for the same estimator. " +
            "At B = 87/55 the ray-average precision matches the column. At B = 4 the per-reading precision matches.";
        yield return "";
        yield return "The structured gain averages voxel RMSE reductions across five scenes and 40 seed clusters. " +
            "Approximate one-sided 95% lower bounds share a bootstrap adjustment of " + Number(result.CriticalValue) +
            " across all 18 aggregate contrasts. Scene gains are descriptive.";
        foreach (var (name, curve) in new[] { ("Uniform prior", result.Uniform), ("Sparse mixture", result.Sparse) })
        {
            yield return "";
            yield return $"## {name}";
            yield return "";
            yield return curve.FirstQualifying is double first
                ? $"The smallest sampled budget with a positive lower bound is {Number(first)}."
                : "No sampled budget has a positive lower bound.";
            yield return "";
            yield return "| Budget | Gain | Lower bound | Qualifies | " + string.Join(" | ", VolumeStudy.Scenes) + " |";
            yield return "|---:|---:|---:|---|---:|---:|---:|---:|---:|---:|";
            foreach (var point in curve.Points)
                yield return $"| {Number(point.Budget)} | {Number(point.Gain)} | {Number(point.Lower95)} | " +
                    (point.Lower95 > 0 ? "yes" : "no") + " | " +
                    string.Join(" | ", VolumeStudy.Scenes.Select(s => Number(point.ByScene[s]))) + " |";
        }
        yield return "";
        yield return "The grid gives no continuous crossing estimate. Costs are synthetic and sparse inference remains experimental.";
    }
}
