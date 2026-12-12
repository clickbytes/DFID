namespace DFID.Sim.Core;

// Dimensionless brightness fraction. A finite Gaussian measurement can fall outside [0, 1].
public sealed record NoisyObservation(int Side, int[] Columns, double? Probe, double? Variance)
{
    public void Validate()
    {
        new Observation(Side, Columns, null).Validate();
        if (Probe.HasValue != Variance.HasValue ||
            Probe is double x && !double.IsFinite(x) ||
            Variance is double v && (!(v > 0) || !double.IsFinite(v)))
            throw new ArgumentException("Supply both finite probe and positive finite variance, or neither.");
    }
}
