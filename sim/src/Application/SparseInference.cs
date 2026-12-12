namespace DFID.Sim.Application;

public sealed record SparseFit(VolumeEstimate Estimate, double? Weight, int Iterations);

/// <summary>Fit a shared low-density prior weight to one array of measured slab means.</summary>
public static class SparseInference
{
    private const double Cut = 0.01;
    private const int Steps = 48;

    public static SparseFit Infer(int side, int slabs, double?[] observations, double noise)
    {
        if (noise == 0) return new(VolumeInference.Infer(side, slabs, observations, noise), null, 0);
        if (side <= 0 || slabs is not (1 or 4) || side % slabs != 0 ||
            observations is null || observations.LongLength != (long)side * side * slabs ||
            !(noise is >= 0.025 and <= 0.25))
            throw new ArgumentException("Expected 1 or 4 equal slabs, a matching array and SD 0 or [0.025,0.25].");

        int measured = 0;
        var ratios = new double[observations.Length];
        foreach (var sample in observations)
        {
            if (sample is not double x) continue;
            if (!(x is >= -4 and <= 5)) throw new ArgumentException("Expected a finite reading in [-4,5].");
            var low = new SparseSegment(x, noise, 0, Cut);
            var high = new SparseSegment(x, noise, Cut, 1);
            // Ratio of the marginal densities under U[0,Cut] and U[0,1].
            ratios[measured++] = Fraction(low.LogMass, high.LogMass) / Cut;
        }
        if (measured == 0) return new(VolumeInference.Infer(side, slabs, observations, noise), null, 0);
        var (weight, iterations) = Fit(ratios.AsSpan(0, measured));
        if (weight == 0) return new(VolumeInference.Infer(side, slabs, observations, noise), 0, 0);

        int n = observations.Length;
        var result = new VolumeEstimate(new double?[n], new double?[n], new double?[n],
            new double?[n], new string[n]);
        double logLow = Math.Log((1 - weight) + weight / Cut);
        double logHigh = Math.Log(1 - weight);
        for (int i = 0; i < n; i++)
        {
            if (observations[i] is not double x)
            {
                result.Status[i] = "MISSING";
                continue;
            }

            var low = new SparseSegment(x, noise, 0, Cut);
            var high = new SparseSegment(x, noise, Cut, 1);
            double mass = Fraction(low.LogMass + logLow, high.LogMass + logHigh);
            result.Mean[i] = mass * low.Mean + (1 - mass) * high.Mean;
            result.Lower95[i] = Quantile(0.025);
            result.Upper95[i] = Quantile(0.975);
            result.Status[i] = side == slabs ? "INFERRED" : "INFERRED_DEPTH_UNRESOLVED";

            double Quantile(double p) => p <= mass
                ? low.Quantile(p / mass)
                : high.Quantile((p - mass) / (1 - mass));
        }

        VolumeInference.NormalizeShares(side, slabs, result);
        return new(result, weight, iterations);
    }

    private static double Fraction(double logLow, double logHigh)
    {
        double scaled = Math.Exp(-Math.Abs(logLow - logHigh));
        return (logLow >= logHigh ? 1 : scaled) / (1 + scaled);
    }

    // The log marginal likelihood is concave, so its score decreases across the interval.
    private static (double Weight, int Iterations) Fit(ReadOnlySpan<double> ratios)
    {
        if (Score(ratios, 0) <= 0) return (0, 0);
        if (Score(ratios, 1) >= 0) return (1, 0);
        double lo = 0, hi = 1;
        for (int i = 0; i < Steps; i++)
        {
            double mid = (lo + hi) / 2;
            if (Score(ratios, mid) > 0) lo = mid;
            else hi = mid;
        }
        return ((lo + hi) / 2, Steps);
    }

    private static double Score(ReadOnlySpan<double> ratios, double w)
    {
        double sum = 0, compensation = 0;
        foreach (double r in ratios)
        {
            double term = (r - 1) / ((1 - w) + w * r);
            if (double.IsNegativeInfinity(term)) return term;
            double y = term - compensation;
            double next = sum + y;
            if (double.IsNegativeInfinity(next)) return next;
            compensation = (next - sum) - y;
            sum = next;
        }
        return sum;
    }
}
