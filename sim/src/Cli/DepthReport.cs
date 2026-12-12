using DFID.Sim.Application;
using System.Globalization;

namespace DFID.Sim.Cli;

internal static class DepthReport
{
    private static string Gain(CoverageGain g) =>
        FormattableString.Invariant($"{g.Mean:F6} [{g.Lower95:F6}, {g.Upper95:F6}]");

    private static string Percent(IntervalScore score) =>
        score.Coverage?.ToString("P2", CultureInfo.InvariantCulture) ?? "UNKNOWN";

    public static IEnumerable<string> Lines(DepthDecision d)
    {
        var primary = d.Conditions.Single(c => c.Name == "matched").Four;
        yield return "# Synthetic depth and budget decision";
        yield return "";
        yield return d.Passed ? "The sparse candidate passed the screening rule." :
            "Retain the uniform prior as the reference. The sparse candidate failed at least one criterion.";
        yield return "";
        yield return $"Matched four-layer RMSE gain on five structured scenes is {Gain(primary.StructuredGain)}. " +
            $"The uniform scene gives {Gain(primary.UniformGain)}.";
        yield return "";
        yield return $"- Positive lower bound on structured gain = {d.StructuredImproved}";
        yield return $"- Uniform-scene margin met = {d.UniformProtected}";
        yield return $"- Both posterior coverage strata within bounds = {d.BothStrataCovered}";
        yield return "";
        yield return "## Estimator gain and coverage";
        yield return "";
        yield return "Positive gain means lower voxel RMSE for the sparse estimator on identical observations. " +
            "Coverage pools slab means across six scenes. Low means are below 0.01. Intervals condition on the fitted weight.";
        yield return "";
        yield return "| Cost | Layers | Sparse weight | Structured gain [95%] | Baseline low | Sparse low | Baseline other | Sparse other |";
        yield return "|---|---:|---:|---|---:|---:|---:|---:|";
        foreach (var c in d.Conditions)
        foreach (var s in new[] { c.Column, c.Four })
            yield return FormattableString.Invariant($"| {c.Name} | {s.Slabs} | {s.MeanWeight:F5} | {Gain(s.StructuredGain)} | {Percent(s.Baseline.Low)} | {Percent(s.Sparse.Low)} | {Percent(s.Baseline.Other)} | {Percent(s.Sparse.Other)} |");
        yield return "";
        yield return "## Matched four-layer diagnostics";
        yield return "";
        yield return "| Scene | Uniform RMSE | Sparse RMSE |";
        yield return "|---|---:|---:|";
        foreach (var pair in primary.Baseline.RmseByScene)
            yield return FormattableString.Invariant($"| {pair.Key} | {pair.Value:F6} | {primary.Sparse.RmseByScene[pair.Key]:F6} |");
        yield return "";
        yield return "Mean interval scores combine width and a penalty for misses. Lower is better.";
        yield return "";
        yield return "| True mean | Uniform score | Sparse score |";
        yield return "|---|---:|---:|";
        static string Score(IntervalScore s) => s.MeanScore?.ToString("F6", CultureInfo.InvariantCulture) ?? "UNKNOWN";
        yield return $"| Below 0.01 | {Score(primary.Baseline.Low)} | {Score(primary.Sparse.Low)} |";
        yield return $"| At least 0.01 | {Score(primary.Baseline.Other)} | {Score(primary.Sparse.Other)} |";
        yield return "";
        yield return "## Exploratory depth contrasts";
        yield return "";
        yield return "Positive gain favors four layers over one for the same estimator. The extra condition spends four times as much on four layers. " +
            "The other conditions hold total budget fixed. Intervals resample whole seeds without multiplicity adjustment.";
        yield return "";
        yield return "| Cost | Uniform prior gain [95%] | Sparse prior gain [95%] |";
        yield return "|---|---|---|";
        foreach (var c in d.Conditions)
            yield return $"| {c.Name} | {Gain(c.BaselineDepthGain)} | {Gain(c.SparseDepthGain)} |";
        yield return "";
        yield return "This Gaussian proxy has no physical detector calibration. The fitted weights describe synthetic inputs. Individual voxel depths remain unresolved.";
    }
}
