namespace DFID.Sim.Application;

public sealed record BudgetAllocation(int Slabs, double BudgetPerRay, double SetupTotal,
    double ExposurePerReading, double ShotVariance, double ReadVariance, double NoiseSd,
    double ColumnEquivalentSd);

/// <summary>Dimensionless independent Gaussian readings with equal exposure per depth slab.</summary>
public sealed record ObservationBudget(double ReferenceSd, double SetupPerReading, double ReadVarianceFraction)
{
    private double Setup(int slabs)
    {
        if (slabs is not (1 or 4) || !double.IsFinite(ReferenceSd) || ReferenceSd <= 0 ||
            !double.IsFinite(SetupPerReading) || SetupPerReading < 0 ||
            ReadVarianceFraction is not (>= 0 and <= 1))
            throw new ArgumentException("Expected 1 or 4 slabs, positive finite SD, nonnegative setup and fraction in [0,1].");
        double setup = slabs * SetupPerReading;
        if (!double.IsFinite(setup)) throw new ArgumentException("Setup total exceeds the numeric range.");
        return setup;
    }

    // Work in standard deviations until the final square. A small fraction can rescue a
    // large ratio, and a short exposure can rescue an otherwise underflowing numerator.
    private double Variance(double fraction, double divisor)
    {
        if (fraction == 0) return 0;
        double scale = Math.Sqrt(fraction);
        int a = Math.ILogB(ReferenceSd), b = Math.ILogB(scale), c = Math.ILogB(divisor);
        double mantissa = Math.ScaleB(ReferenceSd, -a) * Math.ScaleB(scale, -b) / Math.ScaleB(divisor, -c);
        double variance = Math.ScaleB(mantissa * mantissa, 2 * (a + b - c));
        if (!(variance > 0 && double.IsFinite(variance)))
            throw new ArgumentException("A positive variance component is outside the numeric range.");
        return variance;
    }

    public BudgetAllocation Allocate(int slabs, double budgetPerRay)
    {
        double setup = Setup(slabs);
        double exposure = (budgetPerRay - setup) / slabs;
        if (!(exposure > 0 && double.IsFinite(exposure)))
            throw new ArgumentException("A finite ray budget must leave positive exposure after every setup.");
        double shot = Variance(1 - ReadVarianceFraction, Math.Sqrt(exposure));
        double read = Variance(ReadVarianceFraction, exposure);
        double sd = Math.Sqrt(shot + read);
        if (!double.IsFinite(sd)) throw new ArgumentException("Total variance exceeds the numeric range.");
        return new(slabs, budgetPerRay, setup, exposure, shot, read, sd, sd / Math.Sqrt(slabs));
    }

    public double RequiredBudget(int slabs, double targetColumnSd)
    {
        double setup = Setup(slabs);
        double target = targetColumnSd * Math.Sqrt(slabs);
        if (!(target > 0 && double.IsFinite(target)))
            throw new ArgumentException("Expected a positive target with finite per-reading SD.");

        // Solve t² − a t − b² = 0. Scale before squaring to avoid overflow in the discriminant.
        double ratio = ReferenceSd / target;
        double shot = ratio * Math.Sqrt(1 - ReadVarianceFraction);
        double a = shot * shot;
        double b = ratio * Math.Sqrt(ReadVarianceFraction);
        double scale = Math.Max(a, b);
        if (!(scale > 0 && double.IsFinite(scale)))
            throw new ArgumentException("Required exposure is outside the numeric range.");
        double u = (a / scale) / 2, v = b / scale;
        double exposure = scale * (u + Math.Sqrt(u * u + v * v));
        double budget = setup + slabs * exposure;

        // A large setup can absorb the exposure or round it to an unusably coarse step.
        double realized = Allocate(slabs, budget).ColumnEquivalentSd;
        if (Math.Abs(realized / targetColumnSd - 1) > 1e-10)
            throw new ArgumentException("Budget precision cannot resolve the requested column SD.");
        return budget;
    }
}
