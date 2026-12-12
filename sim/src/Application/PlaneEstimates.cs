namespace DFID.Sim.Application;

// Fit once on complete observations. Score one pair of posteriors at a time
// without materializing unused depth shares, masks or per-cell interval arrays.
public sealed class PlaneEstimates
{
    private readonly double?[] readings;
    private readonly SparseInference.Prior prior;
    public int Side { get; }
    public int Slabs { get; }
    public double Weight => prior.Weight;
    public int Iterations => prior.Iterations;

    public PlaneEstimates(int side, int slabs, double?[] observed, double sd)
    {
        if (side is < 1 or > 256 || observed is null || observed.Any(x => !x.HasValue))
            throw new ArgumentException("Expected a complete plane observation.");
        prior = SparseInference.FitPrior(side, slabs, observed, sd)
            ?? throw new ArgumentException("Missing observations.");
        Side = side;
        Slabs = slabs;
        readings = observed;
    }

    internal (double Mean, double Low, double High) Posterior(int index, bool sparse)
    {
        double x = readings[index]!.Value;
        return sparse ? prior.Posterior(x) : BoundedGaussian.Posterior(x, prior.Noise);
    }

    internal (double Lower, double Upper) Confidence(int index) =>
        MeasurementInterval.Bounds(readings[index]!.Value, prior.Noise);
}
