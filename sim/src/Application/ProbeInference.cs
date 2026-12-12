using DFID.Sim.Core;

namespace DFID.Sim.Application;

public sealed record ProbabilityEstimate(string Status, double ProbabilityNear)
{
    public void Validate()
    {
        if (!double.IsFinite(ProbabilityNear) || ProbabilityNear is < 0 or > 1 ||
            Status is not ("UNKNOWN" or "INFERRED") || (Status == "UNKNOWN" && ProbabilityNear != 0.5))
            throw new ArgumentException("Invalid probability or measurement status.");
    }
}

public static class ProbeInference
{
    public static ProbabilityEstimate Run(NoisyObservation input)
    {
        input.Validate();
        if (input.Probe is not double x || input.Variance is not double v) return new("UNKNOWN", 0.5);
        // Equal priors. Keep the exponential argument non-positive even at extreme log odds.
        double logOdds = (x - 0.5) / v;
        double e = Math.Exp(-Math.Abs(logOdds));
        return new("INFERRED", (logOdds >= 0 ? 1 : e) / (1 + e));
    }
}

public sealed record ProbeScore(double Brier, bool Covered95, bool Abstained);

public static class ProbeEvaluation
{
    public static ProbeScore Run(string truth, ProbabilityEstimate estimate)
    {
        if (truth is not ("near" or "far")) throw new ArgumentException("Expected near or far.");
        estimate.Validate();
        double p = estimate.ProbabilityNear;
        double error = p - (truth == "near" ? 1 : 0);
        // The smallest set with >=95% posterior mass contains both states unless one dominates.
        bool covered = truth == "near" ? p > 0.05 : p < 0.95;
        return new(error * error, covered, estimate.Status == "UNKNOWN");
    }
}
