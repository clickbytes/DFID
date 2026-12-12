namespace DFID.Sim.Application;

// A raw, unbounded global mean and two symmetric confidence intervals sharing its center.
public sealed record GlobalInterval(double StandardError, double Lower95, double Upper95, double ExpectedCoverage)
{
    internal static GlobalInterval Create(double mean, double se, double trueSe)
    {
        const double z = 1.959963984540054;
        double expected = 1 - 2 * BoundedGaussian.NormalTail(z * se / trueSe).Probability;
        return new(se, mean - z * se, mean + z * se, expected);
    }

    public bool Contains(double target) => Lower95 <= target && target <= Upper95;
}

public sealed record GlobalEstimate(double Mean, GlobalInterval Naive, GlobalInterval Aware,
    double UniformMean, double SparseMean);

public static class GlobalInference
{
    // The estimator has no interface for the actual calibration draw or paired observation.
    public static GlobalEstimate Infer(int side, int slabs, double?[] readings, double independentSd, double offsetSd)
    {
        if (side <= 0 || slabs is not (1 or 4) || side % slabs != 0 ||
            readings is null || readings.LongLength != (long)side * side * slabs ||
            readings.Any(x => !x.HasValue || !double.IsFinite(x.Value)) ||
            !(independentSd > 0) || !(offsetSd >= 0))
            throw new ArgumentException("Expected complete observations, positive independent SD and nonnegative offset SD.");

        double sd = Math.Sqrt(independentSd * independentSd + offsetSd * offsetSd);
        if (sd is not (>= 0.025 and <= 0.25))
            throw new ArgumentException("Marginal SD outside the supported sparse model range.");
        // Include the full marginal variance in both posterior fits. These ignore correlations.
        var uniform = VolumeInference.Infer(side, slabs, readings, sd);
        var sparse = SparseInference.Infer(side, slabs, readings, sd);
        static double Average(double?[] array) => array.Average(x => x ??
            throw new InvalidOperationException("Unexpected missing scalar in a complete exposure."));
        return WithIntervals(Average(readings), readings.Length, independentSd, offsetSd,
            Average(uniform.Mean), Average(sparse.Estimate.Mean));
    }

    internal static GlobalEstimate WithIntervals(double mean, int count, double independentSd,
        double offsetSd, double uniformMean, double sparseMean)
    {
        double variance = independentSd * independentSd;
        double shared = offsetSd * offsetSd;
        double naive = Math.Sqrt((variance + shared) / count);
        double aware = Math.Sqrt(variance / count + shared);
        return new(mean, GlobalInterval.Create(mean, naive, aware), GlobalInterval.Create(mean, aware, aware),
            uniformMean, sparseMean);
    }
}
