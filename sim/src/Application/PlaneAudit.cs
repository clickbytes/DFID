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
    private readonly double?[] baseline, sparse;
    private readonly int side, slabs, thickness, baselineHits, sparseHits, confidenceHits, empty;
    private readonly double baselineMeanMse, sparseMeanMse;
    private double oracleSum, baselineSum, sparseSum;
    private int next;

    public PlaneAudit(int side, int slabs, double[] targets, double?[] observed, double sd,
        VolumeEstimate baselineFit, VolumeEstimate sparseFit)
    {
        if (side is < 1 or > 256 || slabs is not (1 or 4) || side % slabs != 0 ||
            targets.Length != side * side * slabs || observed.Length != targets.Length)
            throw new ArgumentException("Expected full planes and one or four depth averages.");
        this.side = side;
        this.slabs = slabs;
        this.targets = targets;
        thickness = side / slabs;
        baseline = baselineFit.Mean;
        sparse = sparseFit.Mean;
        (baselineMeanMse, baselineHits) = MeasureMeans(baselineFit);
        (sparseMeanMse, sparseHits) = MeasureMeans(sparseFit);
        for (int j = 0; j < targets.Length; j++)
        {
            var set = MeasurementInterval.From(observed[j], sd);
            if (set.Status == "MISSING") throw new ArgumentException("Incomplete plane measurement.");
            if (set.Status == "EMPTY") empty++;
            if (set.Contains(targets[j]) == true) confidenceHits++;
        }
    }

    private (double Mse, int Hits) MeasureMeans(VolumeEstimate fit)
    {
        if (fit.Mean.Length != targets.Length || fit.Lower95.Length != targets.Length ||
            fit.Upper95.Length != targets.Length) throw new ArgumentException("Mismatched plane estimate.");
        int hits = 0;
        double squared = 0;
        for (int j = 0; j < targets.Length; j++)
        {
            if (targets[j] is not (>= 0 and <= 1) || fit.Mean[j] is not double value ||
                value is not (>= 0 and <= 1) || fit.Lower95[j] is not double lo ||
                fit.Upper95[j] is not double hi || !(0 <= lo && lo <= hi && hi <= 1))
                throw new ArgumentException("Invalid plane estimate or target.");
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
            double a = x - targets[j], b = x - baseline[j]!.Value, c = x - sparse[j]!.Value;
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
