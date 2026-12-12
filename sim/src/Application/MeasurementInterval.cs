namespace DFID.Sim.Application;

/// <summary>Pointwise Gaussian confidence set for a single bounded slab mean.</summary>
public sealed record MeasurementInterval(string Status, double? Lower, double? Upper)
{
    private const double Z975 = 1.959963984540054;

    public static MeasurementInterval From(double? observed, double noise)
    {
        if (!double.IsFinite(noise) || noise < 0)
            throw new ArgumentOutOfRangeException(nameof(noise), "Expected a finite nonnegative noise SD.");
        if (observed is not double x) return new("MISSING", null, null);
        if (!double.IsFinite(x))
            throw new ArgumentOutOfRangeException(nameof(observed), "Expected a finite reading or null.");

        // Intersect the interval with the support. Clamping both endpoints would turn
        // a disjoint interval into a spurious point estimate at zero or one.
        double radius = Z975 * noise;
        double lower = Math.Max(0, x - radius);
        double upper = Math.Min(1, x + radius);
        if (lower > upper) return new("EMPTY", null, null);
        return new(noise == 0 ? "EXACT" : "INTERVAL", lower, upper);
    }

    public bool? Contains(double mean)
    {
        if (!(mean is >= 0 and <= 1))
            throw new ArgumentOutOfRangeException(nameof(mean), "Expected a true slab mean in [0,1].");
        return Status switch
        {
            "MISSING" when Lower is null && Upper is null => null,
            "EMPTY" when Lower is null && Upper is null => false,
            "EXACT" when Lower == Upper && Lower is >= 0 and <= 1 => mean == Lower,
            "INTERVAL" when Lower >= 0 && Lower <= Upper && Upper <= 1 => Lower <= mean && mean <= Upper,
            _ => throw new InvalidOperationException("Inconsistent measurement interval.")
        };
    }
}
