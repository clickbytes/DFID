namespace DFID.Sim.Application;

public sealed record TracerPair(string Region, string Lineage, double Observed, double Sigma, double Candidate, double Baseline);
public sealed record PairedInputs(string Schema, string Dataset, string CalibrationId, string Unit,
    string Tracer, TracerPair[] Rows);

public sealed record PairedResidual(string Region, double CandidateZ, double BaselineZ, double Improvement);
public sealed record ResidualReport(PairedResidual[] Regions, double MeanSquaredCandidateZ,
    double MeanSquaredBaselineZ, double MeanPairedImprovement);

public static class ArchiveResiduals
{
    // One matched residual pair per independent held-out lineage. No fitting occurs during replay.
    public static ResidualReport Score(ArchiveManifest m, PairedInputs p)
    {
        if (p.Schema != "dfid-s07-pairs/1" || p.Dataset != m.Dataset || p.CalibrationId != m.CalibrationId ||
            p.Unit != m.Unit || p.Tracer != m.HeldOutTracer || p.Rows is null ||
            p.Rows.Length != m.HeldOutLineage.Length ||
            p.Rows.Any(r => r is null || !ArchiveAudit.Named(r.Region) || !(r.Sigma > 0 && double.IsFinite(r.Sigma))) ||
            p.Rows.Select(r => r.Region).Distinct(StringComparer.OrdinalIgnoreCase).Count() != p.Rows.Length ||
            !m.HeldOutLineage.ToHashSet().SetEquals(p.Rows.Select(r => r.Lineage)))
            throw new ArgumentException("Incompatible S07 pairs, units, calibration, tracer, uncertainty or lineage.");
        var residuals = p.Rows.Select(r =>
        {
            double a = (r.Candidate - r.Observed) / r.Sigma;
            double b = (r.Baseline - r.Observed) / r.Sigma;
            if (!(double.IsFinite(a * a * p.Rows.Length) && double.IsFinite(b * b * p.Rows.Length)))
                throw new ArgumentException("S07 residual exceeds the supported numerical range.");
            return new PairedResidual(r.Region, a, b, b * b - a * a);
        }).ToArray();
        return new(residuals, residuals.Average(r => r.CandidateZ * r.CandidateZ),
            residuals.Average(r => r.BaselineZ * r.BaselineZ), residuals.Average(r => r.Improvement));
    }
}
