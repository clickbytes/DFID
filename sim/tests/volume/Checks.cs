using static DFID.Sim.Simulation.VolumeGenerator;

static void Require(bool ok, string description)
{
    if (!ok) throw new InvalidOperationException(description);
}

static void Invalid(Action check)
{
    try { check(); }
    catch (ArgumentException) { return; }
    throw new InvalidOperationException("Accepted invalid input");
}

static void Near(double a, double b, double epsilon, string name) =>
    Require(Math.Abs(a - b) <= epsilon, $"{name}: {a} differs from {b}");

string[] scenarios = ["uniform", "gaussian-cloud", "filaments", "overlapping-clouds", "moving-cloud", "multi-component"];
const int seed = -17;
foreach (var scenario in scenarios)
{
    const int n = 32;
    var field = Generate(scenario, n, seed, 1000, 0);
    Require(field.Length == n*n*n && field.All(d => d is >= 0 and <= 1), "bounds");
    Require((field.Min() == field.Max()) == (scenario == "uniform"), "constant only in uniform case");
    Require(field.SequenceEqual(Generate(scenario, n, seed, 1000, 0)), "deterministic scene");
    Require(!field.SequenceEqual(Generate(scenario, n, -seed, 1000, 0)), "signed seed sensitivity");
    bool same = field.SequenceEqual(Generate(scenario, n, seed, 1000, 1));
    Require(same == (scenario != "moving-cloud"), "motion isolated");
    var coarse = Generate(scenario, 16, seed, 1000, 0);
    var fine = Generate(scenario, 64, seed, 1000, 0);
    Near(coarse.Average(), fine.Average(), 0.0005, scenario + " mass convergence");
    var full = Observe(field, n, 1, seed, 0, 0);
    var slabs = Observe(field, n, 4, seed, 0, 0);
    for (int i = 0; i < full.Length; i++)
    {
        double average = 0;
        for (int s = 0; s < 4; s++) average += slabs[s*n*n+i]!.Value / 4;
        Near(full[i]!.Value, average, 1e-14, "slab-integrated flux");
    }
}

var ramp = Enumerable.Range(0, 4096).Select(i => i / 4096.0).ToArray();
var binned = Observe(ramp, 16, 4, seed, 0, 0);
for (int s = 0; s < 4; s++)
for (int p = 0; p < 256; p++)
    Near(binned[256*s+p]!.Value, ((4*s+1.5)*256+p)/4096, 0, "depth and pixel order");

// Recover the Gaussian centre from three adjacent log densities, independent of the true width.
static double Center(double[] field, int z)
{
    int mid = (z*32+16)*32+16;
    double a = Math.Log(field[mid-1]), b = Math.Log(field[mid]), c = Math.Log(field[mid+1]);
    return (0.5 + (a - c)/(2 * (a + c - 2 * b))) / 32;
}
var moving = Generate("moving-cloud", 32, seed, 1000, 0);
var later = Generate("moving-cloud", 32, seed, 1000, 1000);
Near(Center(moving,0) - Center(moving,31), 0.0001 * 31 / 32, 1e-12, "near and far emission times");
Near(Center(later,0) - Center(moving,0), 0.1, 1e-12, "transverse translation");
Require(moving.SequenceEqual(Generate("moving-cloud", 32, seed, 1001, 1)), "same emission epochs");

// Add the four ground-truth fields and independently sum their projections.
var scene = Generate("multi-component", 32, seed, 1000, 0);
var parts = Components(32, seed);
double[][] fields = [parts.Background, parts.DiffuseCloud, parts.CompactCloud, parts.Filament];
double[] weights = [0.05, 0.25, 0.40, 0.30];
for (int i = 0; i < fields.Length; i++)
    Require(fields[i].Average() > 0 && fields[i].Max() <= weights[i], "component weights");
for (int i = 0; i < scene.Length; i++)
    Near(fields.Sum(f => f[i]), scene[i], 1e-14, "pointwise component sum");
var combined = Observe(scene, 32, 4, seed, 0, 0);
var contributions = fields.Select(f => Observe(f, 32, 4, seed, 0, 0)).ToArray();
for (int i = 0; i < combined.Length; i++)
    Near(contributions.Sum(f => f[i]!.Value), combined[i]!.Value, 1e-14, "projected component sum");

var empty = new double[128*128*128];
var noise = Observe(empty, 128, 4, seed, 1, 0);
var partial = Observe(empty, 128, 4, seed, 0.5, 0.25);
var noiseless = Observe(empty, 128, 4, seed, 0, 0.25);
var largeMask = Observe(empty, 128, 4, seed, 1, 0.5);
Require(noise.SequenceEqual(Observe(empty,128,4,seed,1,0)), "noise replay");
Require(Observe(empty,128,4,seed,0,1).All(x => x is null), "fully missing");
Near(partial.Count(x => x is null) / (double)noise.Length, 0.25, 0.01, "mask rate");
for (int i = 0; i < noise.Length; i++)
{
    Require(noiseless[i] == (partial[i].HasValue ? 0.0 : null), "stable missing mask and valid zero");
    Require(partial[i] is null || partial[i] == noise[i]*0.5, "retained noise across paired runs");
    Require(partial[i] is not null || largeMask[i] is null, "nested masks");
}
Near(noise.Average()!.Value, 0, 0.02, "unclipped Gaussian mean");
Near(noise.Average(x => x!.Value*x.Value), 1, 0.03, "unclipped Gaussian second moment");
Near(largeMask.Average()!.Value, 0, 0.02, "masked noise mean");
Near(largeMask.Where(x => x.HasValue).Average(x => x!.Value*x.Value), 1, 0.04, "masked second moment");

Invalid(() => Generate("uniform", 8, 1, 1000, 0));
Invalid(() => Generate("uniform", 24, 1, 1000, 0));
Invalid(() => Generate("other", 16, 1, 1000, 0));
Invalid(() => Generate("uniform", 16, 1, 0.5, 0));
Invalid(() => Generate("uniform", 16, 1, 1000, double.NaN));
Invalid(() => Observe(ramp, 16, 2, 1, 0, 0));
Invalid(() => Observe(ramp, 32, 4, 1, 0, 0));
Invalid(() => Observe(ramp, 16, 1, 1, double.NaN, 0));
Invalid(() => Observe(ramp, 16, 1, 1, 0, -0.1));
ramp[10] = double.NaN;
Invalid(() => Observe(ramp, 16, 1, 1, 0, 1));
Console.WriteLine("PASS six volume scenarios, motion, normalization, mask independence and slab geometry");
