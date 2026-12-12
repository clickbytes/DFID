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

    /// <summary>Fit complete observations at SD in [0.025, 0.25]. Borrow the input
    /// array unchanged until construction of the last PlaneAudit using this fit completes.</summary>
    public PlaneEstimates(int side, int slabs, double?[] observed, double sd)
    {
        ArgumentNullException.ThrowIfNull(observed);
        if (!(sd is >= .025 and <= .25))
            throw new ArgumentOutOfRangeException(nameof(sd), "Expected plane SD in [0.025, 0.25].");
        if (side is < 1 or > 256 || observed.Any(x => !x.HasValue))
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
