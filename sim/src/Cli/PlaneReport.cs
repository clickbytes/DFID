namespace DFID.Sim.Cli;

internal static class PlaneReport
{
    internal static IEnumerable<string> Lines(PlaneSettings p, IEnumerable<PlaneRow> rows,
        IEnumerable<PlaneTimes> times, bool passed)
    {
        yield return "# Plane execution check";
        yield return "";
        yield return $"Side {p.Side}, common seed {p.Seed}. Execution checks passed = {passed}. " +
            "The oracle broadcasts noiseless means. Its RMSE bounds only the piecewise constant representation.";
        yield return "";
        yield return "| Scene | K | Oracle RMSE | Uniform RMSE | Sparse RMSE | Confidence coverage |";
        yield return "|---|---:|---:|---:|---:|---:|";
        foreach (var row in rows)
        foreach (var r in new[] { row.Column.Result, row.Four.Result })
            yield return FormattableString.Invariant($"| {row.Scene} | {r.Slabs} | {r.OracleRmse:F6} | {r.Baseline.VoxelRmse:F6} | {r.Sparse.VoxelRmse:F6} | {(double)r.ConfidenceHits/r.Count:P2} |");
        yield return "";
        yield return $"Maximum managed allocation for noiseless projection was {times.Max(x => x.ProjectionBytes)} bytes. " +
            $"One dense input would occupy {8L*p.Side*p.Side*p.Side} bytes. See performance.json for the separate process peak.";
        yield return "";
        yield return "Confidence sets target slab means under known Gaussian noise. This single synthetic realization gives no generalization test.";
    }
}
