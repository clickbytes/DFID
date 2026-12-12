using DFID.Sim.Application;

static void Require(bool ok, string detail)
{
    if (!ok) throw new InvalidOperationException(detail);
}

static void Reject(Action run)
{
    try { run(); }
    catch (ArgumentException) { return; }
    throw new InvalidOperationException("Accepted an invalid argument.");
}

static void Close(double? actual, double expected, double tolerance = 5e-13)
{
    Require(actual.HasValue && Math.Abs(actual.Value - expected) <= tolerance,
        $"Expected {expected:R}, got {actual:R}.");
}

static void Check(double observation, double sd, double mean, double lower, double upper)
{
    var value = VolumeInference.Infer(1, 1, [observation], sd);
    Require(value.Status[0] == "INFERRED" && value.NearProbability[0] is null, "Unknown depth for one slab.");
    Close(value.Mean[0], mean);
    Close(value.Lower95[0], lower);
    Close(value.Upper95[0], upper);
    var mirror = VolumeInference.Infer(1, 1, [1 - observation], sd);
    Close(mirror.Mean[0], 1 - mean);
    Close(mirror.Lower95[0], 1 - upper);
    Close(mirror.Upper95[0], 1 - lower);
}

// Independent high-precision reference via quadrature and CDF bisection. See reference.py.
Check(-0.2, 0.1, 0.037321553282284085, 0.0010646986671604742, 0.1254103920936519);
Check(0.0, 0.1, 0.07978845608028654, 0.003133798202142659, 0.2241402727604945);
Check(0.2, 0.3, 0.32426846019680994, 0.017139069113117106, 0.8018327129773698);
Check(0.5, 0.8, 0.5, 0.02821698565282593, 0.9717830143471741);
Check(0.499, 1.0, 0.4999194108466607, 0.026998364738036535, 0.9729755253904686);
Check(-8.0, 1.0, 0.12118899297979713, 0.003116269315386299, 0.44151572341553774);
Check(-8.001, 1.0, 0.12117484599631238, 0.0031158918507687844, 0.44146564463643184);
Check(0.001, 1.001, 0.4600185966325563, 0.021408057444187695, 0.9653743132398084);
Check(-100.0, 0.1, 9.9999800001e-05, 2.531778234606344e-06, 0.0003688868961382049);
Check(-100000000.0, 1000.0, 0.009999999998, 0.00025317807981726045, 0.03688879453064656);
Check(-1000000000000.0, 10000000.0, 0.4991666680555518, 0.024878510071774218, 0.9748777381940437);
Check(0.125, double.MaxValue, 0.5, 0.025, 0.975);
Check(-double.MaxValue, double.MaxValue, 0.5, 0.025, 0.975);
Check(-1e250, 1e-250, 0, 0, 0);
Check(0.375, double.Epsilon, 0.375, 0.375, 0.375);
Close(VolumeInference.Infer(1, 1, [-1e308], 0.01).Mean[0], 1e-312, 2 * double.Epsilon);

const int side = 8, area = side * side;
var observed = new double?[area * 4];
observed[0] = 0;
observed[area] = 0.25;
observed[2 * area] = 0.75;
observed[3 * area] = 1;
observed[1] = 0;
for (int i = 0; i < 4; i++) observed[2 + i * area] = 0;
var estimate = VolumeInference.Infer(side, 4, observed, 0);
for (int i = 0; i < 4; i++)
{
    int j = i * area;
    Close(estimate.Mean[j], observed[j]!.Value);
    Close(estimate.Lower95[j], observed[j]!.Value);
    Close(estimate.Upper95[j], observed[j]!.Value);
    Close(estimate.NearProbability[j], observed[j]!.Value / 2);
    Require(estimate.NearProbability[j + 1] is null, "Missing companion must suppress all shares.");
    Require(estimate.NearProbability[j + 2] is null, "No intensity means no share.");
    Require(estimate.Status[j + 2] == "EXACT" && estimate.Mean[j + 2] == 0, "Known zero.");
    Require(estimate.Status[j + 3] == "MISSING" && estimate.Mean[j + 3] is null &&
        estimate.Lower95[j + 3] is null && estimate.Upper95[j + 3] is null, "Missing signal.");
}
Require(estimate.Status[area] == "EXACT_DEPTH_UNRESOLVED", "Missing ambiguity.");
var noisy = VolumeInference.Infer(side, 4, observed, 0.015);
Require(noisy.Status[0] == "INFERRED_DEPTH_UNRESOLVED" && noisy.Mean[0] > 0, "Noise at boundary.");
Close(noisy.NearProbability[2], 0.25);
Require(VolumeInference.Infer(4, 4, Enumerable.Repeat<double?>(0.5, 64).ToArray(), 0).Status[0] == "EXACT",
    "Per-sample depth is resolved when thickness is one.");

foreach (int n in new[] { 1, 2, 4, 7, 128 })
foreach (double mean in new[] { 0, 0.01, 0.375, 0.99, 1 })
{
    var (near, far) = VolumeInference.Alternatives(n, mean);
    Close(near.Average(), mean);
    Close(far.Average(), mean);
    Require(near.All(d => d is >= 0 and <= 1) && near.SequenceEqual(far.Reverse()), "Allocation mismatch.");
    Require(near.SequenceEqual(far) == (n == 1 || mean is 0 or 1), "Incorrect degeneracy.");
}

Reject(() => VolumeInference.Infer(side, 4, [], 0));
Reject(() => VolumeInference.Infer(3, 4, new double?[36], 0));
Reject(() => VolumeInference.Infer(side, 2, new double?[2 * area], 0));
Reject(() => VolumeInference.Infer(1, 1, [0], double.NaN));
Reject(() => VolumeInference.Infer(1, 1, [0], -1));
Reject(() => VolumeInference.Infer(1, 1, [double.PositiveInfinity], 1));
Reject(() => VolumeInference.Infer(1, 1, [-0.01], 0));
Reject(() => VolumeInference.Alternatives(0, 0));
Reject(() => VolumeInference.Alternatives(1, double.NaN));
Console.WriteLine("PASS slab posterior, tail limits, missingness, normalized shares and ambiguous allocations");

const double sd = 0.1, radius = 1.959963984540054 * sd;
var central = MeasurementInterval.From(0.5, sd);
Close(central.Lower, 0.3040036015459946);
Close(central.Upper, 0.6959963984540054);
Require(central.Contains(0.5 - radius) == true && central.Contains(0.5 + radius) == true,
    "The confidence set includes both endpoints.");
var tail = MeasurementInterval.From(-0.1, sd);
var reflected = MeasurementInterval.From(1.1, sd);
Close(tail.Lower, 0);
Close(tail.Upper, radius - 0.1);
Close(reflected.Lower, 1 - tail.Upper!.Value);
Close(reflected.Upper, 1);
Require(tail.Contains(0) == true && tail.Contains(0.1) == false && reflected.Contains(1) == true,
    "Partial overlap preserves boundary means.");
Require(MeasurementInterval.From(-radius, sd) == new MeasurementInterval("INTERVAL", 0, 0),
    "Touching the support is a singleton.");
var empty = MeasurementInterval.From(Math.BitDecrement(-radius), sd);
var absent = MeasurementInterval.From(null, sd);
Require(empty == new MeasurementInterval("EMPTY", null, null) && empty.Contains(0) == false,
    "A disjoint interval contributes a miss.");
Require(absent == new MeasurementInterval("MISSING", null, null) && absent.Contains(0) is null,
    "A missing reading has no coverage event.");
Close(new[] { absent, tail, empty }.Select(c => c.Contains(0))
    .Average(hit => hit.HasValue ? (hit.Value ? 1d : 0d) : (double?)null), 0.5);
foreach (double x in new[] { 0, 0.25, 1 })
{
    var point = MeasurementInterval.From(x, 0);
    Require(point == new MeasurementInterval("EXACT", x, x) && point.Contains(x) == true,
        "Noiseless reading determines the mean.");
}
Require(MeasurementInterval.From(2, 0).Contains(1) == false, "Impossible noiseless reading.");
Require(MeasurementInterval.From(double.MaxValue, double.MaxValue) == new MeasurementInterval("INTERVAL", 0, 1),
    "Overflowing radius covers the full support.");
Require(MeasurementInterval.From(-double.MaxValue, double.Epsilon).Contains(0) == false,
    "Extreme finite reading with tiny SD.");
Reject(() => MeasurementInterval.From(null, double.NaN));
Reject(() => MeasurementInterval.From(0, -sd));
Reject(() => MeasurementInterval.From(double.PositiveInfinity, sd));
Reject(() => MeasurementInterval.From(double.NaN, sd));
Reject(() => MeasurementInterval.From(0, double.PositiveInfinity));
Reject(() => central.Contains(double.NaN));
Reject(() => absent.Contains(-1));
Reject(() => empty.Contains(1.01));
Console.WriteLine("PASS bounded confidence sets, endpoint symmetry, missing denominators and extremes");
