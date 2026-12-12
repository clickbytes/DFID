using DFID.Sim.Application;
using System.Text.Json;

static void Require(bool ok, string detail)
{
    if (!ok) throw new InvalidOperationException(detail);
}

static void Reject(Action operation)
{
    try { operation(); }
    catch (ArgumentException) { return; }
    throw new InvalidOperationException("Bad input accepted.");
}

// Each voxel is its own slab for this check. Equal numbers of true values below
// the threshold and exactly on it test the strict split, including both tails.
var truth = Enumerable.Range(0, 64).Select(i => i % 2 == 0 ? 0 : .01).ToArray();
double?[] Fill(double x) => Enumerable.Repeat<double?>(x, truth.Length).ToArray();
var estimate = new VolumeEstimate(Fill(.005), Fill(.003), Fill(.009), new double?[64], new string[64]);
var score = DepthScore.Evaluate(4, 4, truth, estimate);
Require(score.Low.Count == 32 && score.Other.Count == 32 && score.Low.Hits == 0 && score.Other.Hits == 0 &&
    Math.Abs(score.Low.MeanScore!.Value - .126) < 1e-14 &&
    Math.Abs(score.Other.MeanScore!.Value - .046) < 1e-14 && Math.Abs(score.VoxelRmse - .005) < 1e-14,
    "Threshold, interval score or RMSE mismatch.");
Reject(() => DepthScore.Evaluate(4, 4, truth, estimate with { Lower95 = Fill(.03) }));
Reject(() => DepthScore.Evaluate(4, 4, truth, estimate with { Mean = Fill(double.NaN) }));
Reject(() => DepthScore.Evaluate(4, 4, truth, estimate with { Mean = new double?[64] }));
Reject(() => DepthScore.Evaluate(4, 4, truth[..63], estimate));

var protocol = new DepthProtocol("test", 16, ["uniform", "structured"], 0, 3, 1000, 0, .05,
    [new("matched",0,0,1,1), new("extra",0,0,1,4)], 100, 25, .90, .99, .002);
DepthCase Make(DepthCondition condition, int seed, string scene, int k)
{
    double sd = new ObservationBudget(.05, 0, 0).Allocate(k, k == 1 ? 1 : condition.FourBudget).NoiseSd;
    int count = 256 * k;
    int low = scene == "uniform" ? 0 : count/2;
    IntervalScore Bucket(int n) => new(n, n*15/16, n*.1);
    var baseline = new DepthScore(.1, Bucket(low), Bucket(count-low));
    return new(seed, scene, condition.Name, k, sd, new string('a',64), .5, 48, baseline,
        baseline with { VoxelRmse = scene == "uniform" ? .101 : .08 });
}
var rows = (from c in protocol.Conditions from seed in Enumerable.Range(0, 3)
            from scene in protocol.Scenes from k in new[] {1,4} select Make(c,seed,scene,k)).ToArray();
DepthDecision Study(DepthCase[] input) => DepthStudy.Review(protocol, input);
var decision = Study(rows);
Require(decision.Passed && JsonSerializer.Serialize(Study(rows.Reverse().ToArray())) ==
    JsonSerializer.Serialize(decision), "Passing data or permutation failed.");

DepthCase[] Change(Func<DepthCase,DepthCase> alter) =>
    rows.Select(r => r.Condition == "matched" && r.Slabs == 4 ? alter(r) : r).ToArray();
Require(!Study(Change(r => r with { Sparse = r.Baseline })).StructuredImproved, "Zero gain accepted.");
Require(!Study(Change(r => r with { Sparse = r.Sparse with { VoxelRmse = .11 } })).UniformProtected,
    "Harm to uniform control accepted.");
Require(!Study(Change(r => r with { Sparse = r.Sparse with { Low = r.Sparse.Low with { Hits = 0 } } })).BothStrataCovered,
    "Severe undercoverage accepted.");
DepthScore NoLow(DepthScore s) => new(s.VoxelRmse, new(0,0,0), IntervalScore.Pool([s.Low, s.Other]));
Require(!Study(rows.Select(r => r with { Sparse = NoLow(r.Sparse), Baseline = NoLow(r.Baseline) }).ToArray())
    .BothStrataCovered, "Missing low stratum accepted.");
Reject(() => Study(rows[1..]));
Reject(() => Study([rows[1], ..rows[1..]]));
Reject(() => Study(Change(r => r with { Seed = r.Seed + 10 })));
Reject(() => Study(Change(r => r with { Weight = double.NaN })));
Reject(() => Study(Change(r => r with { Sd = double.PositiveInfinity })));
Reject(() => Study(Change(r => r with { Sparse = r.Sparse with { VoxelRmse = double.NaN } })));
Reject(() => Study(Change(r => r with { Sparse = r.Sparse with { Low = new(0,1,0) } })));
Reject(() => Study([rows[0] with { ObservationSha256 = new string('b',64) }, ..rows[1..]]));
Console.WriteLine("PASS depth scoring, paired invariance, malformed cells, decision failures and empty strata");
PlaneChecks.Run();
