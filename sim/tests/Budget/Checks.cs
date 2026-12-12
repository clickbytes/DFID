using DFID.Sim.Application;

static void Require(bool ok, string detail)
{
    if (!ok) throw new InvalidOperationException(detail);
}

static void Relative(double actual, double expected, double tolerance = 2e-13)
{
    Require(double.IsFinite(actual) &&
        (expected == 0 ? actual == 0 : Math.Abs(actual / expected - 1) <= tolerance),
        $"Expected {expected:R}, got {actual:R}.");
}

static void Reject(Action operation)
{
    try { operation(); }
    catch (ArgumentException) { return; }
    throw new InvalidOperationException("Invalid budget accepted.");
}

var shotOnly = new ObservationBudget(0.05, 0, 0);
Relative(shotOnly.Allocate(1, 1).NoiseSd, 0.05);
Relative(shotOnly.Allocate(4, 1).NoiseSd, 0.10);
Relative(shotOnly.Allocate(4, 4).NoiseSd, 0.05);
Relative(shotOnly.RequiredBudget(4, 0.05), 1);

var setupOnly = shotOnly with { SetupPerReading = 0.05 };
Relative(setupOnly.RequiredBudget(4, setupOnly.Allocate(1, 1).ColumnEquivalentSd), 1.15);
var mixed = setupOnly with { ReadVarianceFraction = 0.25 };
var four = mixed.Allocate(4, 1);
Require(four.Slabs == 4 && four.BudgetPerRay == 1, "Allocation metadata changed.");
Relative(four.SetupTotal, 0.2);
Relative(four.ExposurePerReading, 0.2);
Relative(four.ShotVariance, 0.009375);
Relative(four.ReadVariance, 0.015625);
Relative(four.NoiseSd, Math.Sqrt(0.025));
Relative(four.ColumnEquivalentSd, Math.Sqrt(0.00625));
Relative(mixed.RequiredBudget(4, mixed.Allocate(1, 1).NoiseSd), 87.0 / 55);

foreach (int k in new[] {1, 4})
foreach (double f in new[] {0, 1e-14, 0.25, 0.5, 0.99999999999999, 1})
{
    var model = mixed with { ReadVarianceFraction = f };
    double previous = double.PositiveInfinity;
    foreach (double budget in new[] {0.25, 0.5, 1, 4, 100, 1e10})
    {
        var allocation = model.Allocate(k, budget);
        double t = budget/k - 0.05;
        Relative(allocation.ExposurePerReading, t);
        Relative(allocation.ShotVariance, 0.05*0.05*(1-f)/t);
        Relative(allocation.ReadVariance, 0.05*0.05*f/(t*t));
        Relative(allocation.ColumnEquivalentSd, 0.05*Math.Sqrt(((1-f)/t + f/(t*t))/k));
        Require(allocation.ColumnEquivalentSd < previous, "More budget must reduce equivalent noise.");
        previous = allocation.ColumnEquivalentSd;
        Relative(model.RequiredBudget(k, previous), budget);
    }
    // One unit of exposure normalizes the per-reading SD independently of f.
    Relative(model.Allocate(k, 1.05*k).NoiseSd, model.ReferenceSd);
    Relative(model.RequiredBudget(k, model.ReferenceSd / Math.Sqrt(k)), 1.05*k);
}

// Extreme representable answers despite overflowing or underflowing naive squares.
Relative(new ObservationBudget(1e200, 0, 0).Allocate(1, 1e200).ShotVariance, 1e200);
Relative(new ObservationBudget(1e-200, 0, 1).Allocate(1, 1e-200).ReadVariance, 1);
Relative(new ObservationBudget(1e200, 0, 1).RequiredBudget(1, 1), 1e200);
Relative(new ObservationBudget(1e-200, 0, 1).RequiredBudget(1, 1), 1e-200);
Relative(new ObservationBudget(1e150, 0, 0).RequiredBudget(4, 1), 1e300);
Relative(new ObservationBudget(1e-150, 0, 0).RequiredBudget(4, 1), 1e-300);
var edge = mixed.Allocate(4, Math.BitIncrement(0.2));
Require(edge.ExposurePerReading > 0 && double.IsFinite(edge.NoiseSd), "Feasible next budget rejected.");

foreach (var bad in new[] {0, -1.0, double.NaN, double.PositiveInfinity, double.NegativeInfinity})
{
    Reject(() => mixed.Allocate(1, bad));
    Reject(() => mixed.RequiredBudget(4, bad));
    Reject(() => (mixed with { ReferenceSd = bad }).Allocate(1, 1));
    Reject(() => (mixed with { ReferenceSd = bad }).RequiredBudget(4, 1));
}
foreach (double bad in new[] {-0.01, 1.01, double.NaN, double.PositiveInfinity})
    Reject(() => (mixed with { ReadVarianceFraction = bad }).Allocate(4, 1));
foreach (double bad in new[] {-0.01, double.MaxValue, double.NaN, double.PositiveInfinity})
    Reject(() => (mixed with { SetupPerReading = bad }).RequiredBudget(4, 1));
foreach (var bad in new[] {-1, 0, 2, 3, 5})
{
    Reject(() => mixed.Allocate(bad, 1));
    Reject(() => mixed.RequiredBudget(bad, 1));
}
Reject(() => mixed.Allocate(4, 0.2));
Reject(() => mixed.Allocate(4, Math.BitDecrement(0.2)));
Reject(() => shotOnly.Allocate(4, double.Epsilon));
Reject(() => mixed.RequiredBudget(1, 1e15)); // Exposure disappears when added to setup.
Reject(() => mixed.RequiredBudget(1, 1e10)); // Setup rounding defeats the target.
Reject(() => mixed.RequiredBudget(1, double.Epsilon));
Reject(() => new ObservationBudget(1e200, 0, 0).Allocate(1, 1));
Reject(() => new ObservationBudget(1e-200, 0, 1).Allocate(1, 1));
Reject(() => new ObservationBudget(1.5e154, 0, 0.5).Allocate(1, 1));
Console.WriteLine("PASS exposure, setup, Gaussian cost decomposition, inverse precision and invalid inputs");
