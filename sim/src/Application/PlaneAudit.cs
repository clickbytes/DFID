namespace DFID.Sim.Application;

public sealed record PlaneError(double VoxelMse, double MeanMse, double IdentityError, int PosteriorHits)
{
    public double VoxelRmse => Math.Sqrt(VoxelMse);
}
public sealed record PlaneResult(int Slabs, int Count, double OracleMse, int ConfidenceHits,
    int EmptyConfidenceSets, PlaneError Baseline, PlaneError Sparse)
{
    public double OracleRmse => Math.Sqrt(OracleMse);
}

// Accumulate direct squared error on a second pass. This does not derive the
// measured error from the identity being tested. No density cube is retained.
public sealed class PlaneAudit
{
    private readonly double[] targets;
    private readonly double[] baseline, sparse;
    private readonly int side, slabs, thickness, baselineHits, sparseHits, confidenceHits, empty;
    private readonly double baselineMeanMse, sparseMeanMse;
    private double oracleSum, baselineSum, sparseSum;
    private int next;

    /// <summary>Borrow the target means through the last Add call. Keep them unchanged
    /// for the entire replay. All posterior means are materialized during construction.</summary>
    public PlaneAudit(double[] targets, PlaneEstimates estimates)
    {
        ArgumentNullException.ThrowIfNull(targets);
        ArgumentNullException.ThrowIfNull(estimates);
        side = estimates.Side;
        slabs = estimates.Slabs;
        if (targets.Length != side * side * slabs)
            throw new ArgumentException("Expected a target for each measurement.");
        this.targets = targets;
        thickness = side / slabs;
        baseline = new double[targets.Length];
        sparse = new double[targets.Length];
        (baselineMeanMse, baselineHits) = MeasureMeans(estimates, false, baseline);
        (sparseMeanMse, sparseHits) = MeasureMeans(estimates, true, sparse);
        for (int j = 0; j < targets.Length; j++)
        {
            var (lo, hi) = estimates.Confidence(j);
            if (lo > hi) empty++;
            if (lo <= targets[j] && targets[j] <= hi) confidenceHits++;
        }
    }

    private (double Mse, int Hits) MeasureMeans(PlaneEstimates estimates, bool useSparse, double[] means)
    {
        int hits = 0;
        double squared = 0;
        for (int j = 0; j < targets.Length; j++)
        {
            var (value, lo, hi) = estimates.Posterior(j, useSparse);
            if (targets[j] is not (>= 0 and <= 1) || value is not (>= 0 and <= 1) ||
                !(0 <= lo && lo <= hi && hi <= 1))
                throw new ArgumentException("Invalid plane estimate or target.");
            means[j] = value;
            if (lo <= targets[j] && targets[j] <= hi) hits++;
            squared += (targets[j] - value) * (targets[j] - value);
        }
        return (squared / targets.Length, hits);
    }

    public void Add(int z, ReadOnlySpan<double> plane)
    {
        if (z != next || z >= side || plane.Length != side * side)
            throw new ArgumentException("Expected exactly one complete plane in depth order.");
        int start = z / thickness * plane.Length;
        double oracle = 0, uniform = 0, mixture = 0;
        for (int i = 0; i < plane.Length; i++)
        {
            double x = plane[i];
            if (x is not (>= 0 and <= 1)) throw new ArgumentException("Invalid density.");
            int j = start + i;
            double a = x - targets[j], b = x - baseline[j], c = x - sparse[j];
            oracle += a*a;
            uniform += b*b;
            mixture += c*c;
        }
        oracleSum += oracle;
        baselineSum += uniform;
        sparseSum += mixture;
        next++;
    }

    public PlaneResult Finish()
    {
        if (next != side) throw new InvalidOperationException("Incomplete plane evaluation.");
        int voxels = side * side * side;
        double oracle = oracleSum / voxels;
        PlaneError Error(double sum, double meanMse, int hits)
        {
            double mse = sum / voxels;
            double residual = Math.Abs(mse - oracle - meanMse);
            if (!(residual <= 1e-10)) throw new InvalidOperationException("Depth MSE identity failed.");
            return new(mse, meanMse, residual, hits);
        }
        return new(slabs, targets.Length, oracle, confidenceHits, empty,
            Error(baselineSum, baselineMeanMse, baselineHits), Error(sparseSum, sparseMeanMse, sparseHits));
    }
}
