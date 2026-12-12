using System.Security.Cryptography;
using System.Text.Json;
using DFID.Sim.Application;
using DFID.Sim.Simulation;

static void Require(bool ok, string detail)
{
    if (!ok) throw new InvalidOperationException(detail);
}

static void Close(double x, double expected) =>
    Require(Math.Abs(x - expected) < 1e-12, $"Expected {expected:R}, got {x:R}.");

static void Reject(Action run)
{
    try { run(); }
    catch (ArgumentException) { return; }
    throw new InvalidOperationException("Invalid input accepted.");
}

// Never use the frozen study seeds here. Exercise all six families in one development block.
var p = new GlobalProtocol("dfid-global-calibration/1", 16, VolumeStudy.Scenes.ToArray(), 700, 6, 1000, 0,
    .05, .1, .005, "global-calibration/v1", .92, .98, .07, .1, 704, 100);
var rows = GlobalExposures.Generate(p).Select(e =>
{
    var before = e.Readings.ToArray();
    var estimate = GlobalInference.Infer(p.Side, e.Slabs, e.Readings, e.IndependentSd, e.OffsetSd);
    Require(before.SequenceEqual(e.Readings), "Mutated input.");
    string digest = Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(before)));
    return new GlobalCase(e.Seed, e.Scene, e.Slabs, e.IndependentSd, e.OffsetSd, e.Truth, digest, estimate);
}).ToArray();
var result = GlobalStudy.Review(p, rows);
Require(!result.Passed && result == GlobalStudy.Review(p, rows.Reverse().ToArray()), "Unexpected development decision.");
foreach (var cell in rows)
{
    var e = cell.Estimate;
    Close(e.Aware.ExpectedCoverage, .95);
    Close(e.Aware.StandardError, Math.Sqrt(0.003125 * 0.003125 + cell.OffsetSd * cell.OffsetSd));
    if (cell.OffsetSd == 0) Require(e.Naive == e.Aware, "Control methods differ.");
    else Require(e.Naive.StandardError < e.Aware.StandardError, "Shared variance lost.");
    Require(!cell.NaiveHit || cell.AwareHit, "Intervals are not nested.");
}
// A raw mean and both confidence bounds can lie outside the latent support.
var extreme = GlobalInference.Infer(2, 1, [-1d, -1d, -1d, -1d], .05, .005);
Require(extreme.Mean == -1 && extreme.Aware.Upper95 < 0 && extreme.UniformMean >= 0,
    "The direct global mean or its interval was clipped.");
var single = GlobalInference.Infer(1, 1, [0.2], .05, .005);
Require(single.Aware == single.Naive && single.Aware.Contains(single.Aware.Lower95) &&
    single.Aware.Contains(single.Aware.Upper95), "Single-reading limit or endpoint coverage.");
Reject(() => GlobalInference.Infer(1, 1, [null], .05, .005));
Reject(() => GlobalInference.Infer(1, 1, [double.NaN], .05, .005));
Reject(() => GlobalInference.Infer(1, 1, [], .05, .005));
Reject(() => GlobalInference.Infer(1, 1, [1d], .05, -.005));
Reject(() => GlobalInference.Infer(1, 1, [0d], 0, .05));
Reject(() => GlobalStudy.Review(p, rows[1..]));
void Tamper(GlobalCase changed) => Reject(() => GlobalStudy.Review(p, [changed, .. rows[1..]]));
Tamper(rows[1]);
Tamper(rows[0] with { Scene = "other" });
Tamper(rows[0] with { Truth = 0 });
Tamper(rows[0] with { ObservationSha256 = "" });
Tamper(rows[0] with { Estimate = rows[0].Estimate with { Mean = 0 } });
Tamper(rows[0] with { Estimate = rows[1].Estimate });
if (args is ["--json"])
    Console.WriteLine(JsonSerializer.Serialize(new { protocol = p, rows, result },
        new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower }));
else Console.WriteLine("PASS B6 development controls, unbounded mean, paired exposure and adverse inputs");
