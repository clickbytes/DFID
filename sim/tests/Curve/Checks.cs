using DFID.Sim.Application;
using DFID.Sim.Simulation;
using System.Security.Cryptography;
using System.Text.Json;

static void Require(bool ok, string detail)
{
    if (!ok) throw new InvalidOperationException(detail);
}

static void Reject(Action run)
{
    try { run(); }
    catch (ArgumentException) { return; }
    throw new InvalidOperationException("Invalid input accepted.");
}

static string Hash(double?[] values) =>
    Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(values)));

var p = new BudgetCurveProtocol("dfid-budget-curve/1", 32, VolumeStudy.Scenes.ToArray(), 700, 4,
    1000, 0, .05, .05, .25, 1, [1, 1.25, 1.5, 87d / 55, 2, 2.5, 3, 3.5, 4], 704, 100, .95);
var arms = p.Allocations();
var cost = new ObservationBudget(p.ReferenceSd, p.Setup, p.ReadFraction);
Require(Math.Abs(cost.RequiredBudget(4, arms[0].NoiseSd) - 87d / 55) < 1e-14 &&
    Math.Abs(arms[4].ColumnEquivalentSd - arms[0].NoiseSd) < 1e-15 &&
    arms[^1].NoiseSd == arms[0].NoiseSd, "Precision anchors changed.");

// Check a full noise vector at all budgets, also across two scenes at the same seed.
double[]? standard = null;
foreach (var scene in p.Scenes.Take(2))
{
    var truth = VolumeGenerator.Generate(scene, p.Side, 700, p.DistanceLy, p.ReceptionYear);
    var clean = VolumeGenerator.Observe(truth, p.Side, 4, 700, 0, 0);
    foreach (var arm in arms.Skip(1))
    {
        var noisy = VolumeGenerator.Observe(truth, p.Side, 4, 700, arm.NoiseSd, 0);
        var residual = noisy.Zip(clean, (a, b) => (a!.Value - b!.Value) / arm.NoiseSd).ToArray();
        standard ??= residual;
        Require(standard.Zip(residual, (a, b) => Math.Abs(a - b) < 1e-14).All(x => x),
            "Noise coupling changed.");
    }
}

var rows = BudgetCurveCases.Generate(p, Hash).ToArray();
var result = BudgetCurveStudy.Review(p, rows);
var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };
var reversed = BudgetCurveStudy.Review(p, rows.Reverse().ToArray());
Require(JsonSerializer.Serialize(result) == JsonSerializer.Serialize(reversed), "Order dependence.");
Reject(() => BudgetCurveStudy.Review(p, rows[1..]));
void Tamper(CurveCase change) => Reject(() => BudgetCurveStudy.Review(p, [change, .. rows[1..]]));
Tamper(rows[1]);
Tamper(rows[0] with { Budget = 3 });
Tamper(rows[0] with { Seed = 709 });
Tamper(rows[0] with { Weight = -1 });
Tamper(rows[0] with { Sd = rows[1].Sd });
Tamper(rows[0] with { SparseRmse = double.NaN });
Tamper(rows[0] with { UniformRmse = -1 });
Tamper(rows[0] with { ObservationSha256 = "" });

// Exact two-seed control. Only sparse B=1 varies across clusters (gain ±1/8).
// The shared critical value must exclude the uniform prior's constant gain of 1/8.
// Uniform scene deliberately opposes the structured scenes and is purely descriptive.
var pair = p with { Count = 2 };
var example = rows.Where(r => r.Seed < 702).Select(r =>
{
    if (r.Slabs == 1) return r with { UniformRmse = .5, SparseRmse = .5 };
    if (r.Scene == "uniform") return r with { UniformRmse = 1, SparseRmse = 1 };
    return r with
    {
        UniformRmse = r.Budget is 1.25 or 3 ? .25 : .375,
        SparseRmse = r.Budget == 1 ? (r.Seed == 700 ? .375 : .625) : .5
    };
}).ToArray();
var control = BudgetCurveStudy.Review(pair, example);
Require(control.CriticalValue == .125 && control.Uniform.FirstQualifying == 1.25 &&
    control.Uniform.Qualifying.SequenceEqual([1.25, 3]) && control.Uniform.Points[0].Lower95 == 0 &&
    control.Uniform.Points[0].ByScene["uniform"] == -.5 && control.Sparse.FirstQualifying is null &&
    control.Sparse.Qualifying.Length == 0, "Incorrect joint correction, control exclusion or grid selection.");

if (args is ["--json"])
    Console.WriteLine(JsonSerializer.Serialize(new { protocol = p, allocations = arms, rows, result }, options));
else Console.WriteLine("PASS B9 resource grid, noise coupling, paired contrasts and joint lower bounds");
