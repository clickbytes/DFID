namespace DFID.Sim.Application;

public sealed record VolumeEstimate(double?[] Mean, double?[] Lower95, double?[] Upper95,
    double?[] NearProbability, string[] Status);

/// <summary>Blind scalar estimation of slab means. No voxel-depth point estimates are made.</summary>
public static class VolumeInference
{
    public static VolumeEstimate Infer(int side, int slabs, double?[] observations, double noise)
    {
        if (side <= 0 || slabs is not (1 or 4) || side % slabs != 0 ||
            observations is null || observations.LongLength != (long)side * side * slabs ||
            !double.IsFinite(noise) || noise < 0)
            throw new ArgumentException("Expected 1 or 4 equal slabs, a matching array and finite nonnegative SD.");

        int count = observations.Length;
        var estimate = new VolumeEstimate(new double?[count], new double?[count], new double?[count],
            new double?[count], new string[count]);
        for (int i = 0; i < count; i++)
        {
            if (observations[i] is not double observed)
            {
                estimate.Status[i] = "MISSING";
                continue;
            }
            if (!double.IsFinite(observed) || (noise == 0 && observed is < 0 or > 1))
                throw new ArgumentException("Invalid finite-support observation or nonfinite input.");
            if (noise == 0)
            {
                estimate.Mean[i] = estimate.Lower95[i] = estimate.Upper95[i] = observed;
                estimate.Status[i] = side == slabs || observed is 0 or 1
                    ? "EXACT" : "EXACT_DEPTH_UNRESOLVED";
            }
            else
            {
                var (mean, low, high) = BoundedGaussian.Posterior(observed, noise);
                estimate.Mean[i] = mean;
                estimate.Lower95[i] = low;
                estimate.Upper95[i] = high;
                estimate.Status[i] = side == slabs ? "INFERRED" : "INFERRED_DEPTH_UNRESOLVED";
            }
        }

        NormalizeShares(side, slabs, estimate);
        return estimate;
    }

    // Equal thickness cancels. Normalize posterior expected intensities only on complete rays.
    internal static void NormalizeShares(int side, int slabs, VolumeEstimate estimate)
    {
        if (slabs == 1) return;
        int area = side * side, count = estimate.Mean.Length;
        for (int ray = 0; ray < area; ray++)
        {
            double? total = 0;
            for (int j = ray; j < count; j += area) total += estimate.Mean[j];
            if (total is > 0)
                for (int j = ray; j < count; j += area)
                    estimate.NearProbability[j] = estimate.Mean[j] / total;
        }
    }

    /// <summary>Opposite extreme allocations along one slab, ordered from near to far.</summary>
    public static (double[] Near, double[] Far) Alternatives(int thickness, double mean)
    {
        if (thickness <= 0 || !double.IsFinite(mean) || mean is < 0 or > 1)
            throw new ArgumentException("Expected a positive thickness and a mean in [0,1].");
        var near = new double[thickness];
        var far = new double[thickness];
        double sum = mean * thickness;
        for (int i = 0; i < thickness; i++)
            near[i] = far[thickness - i - 1] = Math.Clamp(sum - i, 0, 1);
        return (near, far);
    }
}
