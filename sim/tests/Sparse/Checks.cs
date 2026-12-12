using DFID.Sim.Application;

static void Require(bool ok, string detail)
{
    if (!ok) throw new InvalidOperationException(detail);
}

static void Close(double? actual, double expected, double tolerance = 2e-10)
{
    Require(actual.HasValue && Math.Abs(actual.Value - expected) <= tolerance,
        $"Expected {expected:R}, got {actual:R}.");
}

static void Reject(Action run)
{
    try { run(); }
    catch (ArgumentException) { return; }
    throw new InvalidOperationException("Accepted invalid input.");
}

static SparseFit Check(double sd, params double?[] readings)
{
    var copy = readings.ToArray();
    var fit = SparseInference.Infer(2, 1, readings, sd);
    Require(copy.SequenceEqual(readings), "Mutated input.");
    var estimate = fit.Estimate;
    double w = fit.Weight ?? throw new InvalidOperationException("Missing fitted weight.");
    Require(w is >= 0 and <= 1, "Weight outside [0,1].");
    double derivative = 0;
    for (int i = 0; i < readings.Length; i++)
    {
        Require(estimate.NearProbability[i] is null, "Single-slab share must be missing.");
        if (readings[i] is not double x)
        {
            Require(estimate.Mean[i] is null && estimate.Lower95[i] is null &&
                estimate.Upper95[i] is null && estimate.Status[i] == "MISSING", "Imputed a missing scalar.");
            continue;
        }
        Require(estimate.Status[i] == "INFERRED_DEPTH_UNRESOLVED", "Missing ambiguity.");
        double Narrow(double end, int moment = 0) => 100 * Quadrature.Integrate(x, sd, 0, Math.Min(end, 0.01), moment);
        double Broad(double end, int moment = 0) => Quadrature.Integrate(x, sd, 0, end, moment);
        double Mix(double end, int moment = 0) => w * Narrow(end, moment) + (1 - w) * Broad(end, moment);
        double evidence = Mix(1);
        Require(evidence > 0, "Degenerate posterior.");
        derivative += (Narrow(1) - Broad(1)) / evidence;
        double mean = estimate.Mean[i]!.Value;
        double lower = estimate.Lower95[i]!.Value, upper = estimate.Upper95[i]!.Value;
        Require(mean is >= 0 and <= 1 && lower >= 0 && upper <= 1 && lower < upper, "Support violation.");
        Close(mean, Mix(1, 1) / evidence);
        Close(Mix(lower) / evidence, 0.025);
        Close(Mix(upper) / evidence, 0.975);
    }
    // Concavity makes the score sign (or zero at an interior fit) sufficient for optimality.
    Require(w == 0 ? derivative <= 0 : w == 1 ? derivative >= 0 : Math.Abs(derivative) < 1e-8,
        $"Likelihood derivative {derivative:R} at weight {w:R}");
    Require(fit.Iterations == (w is 0 or 1 ? 0 : 48), "Unexpected iteration count.");
    return fit;
}

var low = Check(0.025, -4, -0.2, 0, 0.01);
Require(low.Weight == 1 && low.Estimate.Upper95.All(q => q <= 0.01), "Low-only solution.");
var high = Check(0.025, 0.25, 0.5, 1, 5);
Require(high.Weight == 0, "Broad-only solution.");
var mixed = Check(0.05, -0.1, 0, 0.12, 0.8);
Require(mixed.Weight is > 0 and < 1, "Expected interior optimum.");
Check(0.025, -4, -0.2, 0.21, 5);
Check(0.25, -4, 0.5, 1, 5);
Check(0.025, -0.20001, 0.21001, 1.20001, null);
Check(0.1, 0.0, null, null, 0.95);
Check(0.25, 0.2, 0.1, 0.3, 0.4);
// The two informative readings give likelihood-score roots just inside the boundaries.
var nearZero = Check(0.05, 0.08938945878082362, 1, null, null);
var nearOne = Check(0.05, -0.1, 0.12272062934791904, null, null);
Require(nearZero.Weight is > 0 and < 0.00001 && nearOne.Weight is > 0.99999 and < 1,
    "Interior solutions must not be rounded to endpoint priors.");
var reversed = Check(0.05, 0.8, 0.12, 0, -0.1);
Close(reversed.Weight, mixed.Weight!.Value, 1e-13);
Close(reversed.Estimate.Mean[0], mixed.Estimate.Mean[3]!.Value, 1e-13);

var sparse = new double?[64];
sparse[0] = 0;
sparse[16] = 0.15;
sparse[32] = 0.5;
sparse[48] = 0.65;
sparse[1] = 0;
var partial = SparseInference.Infer(4, 4, sparse, 0.05);
Require(partial.Estimate.Status[0] == "INFERRED", "Resolved single-cell slab.");
Close(Enumerable.Range(0, 4).Sum(i => partial.Estimate.NearProbability[16*i]), 1);
Require(Enumerable.Range(0, 4).All(i => partial.Estimate.NearProbability[16*i + 1] is null),
    "Incomplete ray must not assign shares.");
var complete = SparseInference.Infer(4, 1, sparse.Where(x => x.HasValue).Concat(new double?[11]).ToArray(), 0.05);
Close(complete.Weight, partial.Weight!.Value);

var absent = SparseInference.Infer(2, 1, new double?[4], 0.25);
Require(absent.Weight is null && absent.Iterations == 0 && absent.Estimate.Status.All(s => s == "MISSING"),
    "Missing values must not fit the prior.");
var exact = SparseInference.Infer(2, 1, [0, 0.75, null, 1], 0);
Require(exact.Weight is null && exact.Iterations == 0 && exact.Estimate.Mean.SequenceEqual([0, 0.75, null, 1]) &&
    exact.Estimate.Status.SequenceEqual(["EXACT", "EXACT_DEPTH_UNRESOLVED", "MISSING", "EXACT"]),
    "Exact observations must bypass fitting.");

Reject(() => SparseInference.Infer(1, 1, [-0.01], 0));
Reject(() => SparseInference.Infer(1, 1, [double.NaN], 0.05));
Reject(() => SparseInference.Infer(1, 1, [double.PositiveInfinity], 0.05));
Reject(() => SparseInference.Infer(1, 1, [-4.001], 0.05));
Reject(() => SparseInference.Infer(1, 1, [5.001], 0.05));
Reject(() => SparseInference.Infer(1, 1, [0], double.NaN));
Reject(() => SparseInference.Infer(1, 1, [0], 0.01));
Reject(() => SparseInference.Infer(1, 1, [0], 0.26));
Reject(() => SparseInference.Infer(2, 4, new double?[16], 0.1));
Reject(() => SparseInference.Infer(2, 1, [], 0.1));
Console.WriteLine("PASS sparse likelihood, equal-tail quantiles, endpoints, tails, masks and exact controls");
