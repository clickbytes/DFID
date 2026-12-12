namespace DFID.Sim.Application;

public sealed record GlobalProtocol(string Schema, int Side, string[] Scenes, int FirstSeed, int Count,
    double DistanceLy, double ReceptionYear, double ColumnSd, double FourSd, double OffsetSd, string OffsetStream,
    double CoverageFloor, double CoverageCeiling, double NaiveTolerance, double GainFloor,
    int BootstrapSeed, int Resamples);

public sealed record GlobalCase(int Seed, string Scene, int Slabs, double IndependentSd, double OffsetSd,
    double Truth, string ObservationSha256, GlobalEstimate Estimate)
{
    public bool NaiveHit => Estimate.Naive.Contains(Truth);
    public bool AwareHit => Estimate.Aware.Contains(Truth);
}

public sealed record GlobalError(double Bias, double Rmse);
public sealed record GlobalSummary(int Count, int NaiveHits, int AwareHits, double NaiveCoverage,
    double AwareCoverage, double ExpectedNaive, double ExpectedAware, GlobalError Direct, GlobalError Uniform,
    GlobalError Sparse);
public sealed record GlobalScreen(int Slabs, GlobalSummary Control, GlobalSummary Challenge, CoverageGain CoverageGain,
    bool ControlPassed, bool AwarePassed, bool NaivePassed, bool GainPassed)
{
    public bool Passed => ControlPassed && AwarePassed && NaivePassed && GainPassed;
}
public sealed record GlobalDecision(bool Passed, GlobalScreen Column, GlobalScreen Four);

public static class GlobalStudy
{
    private static GlobalSummary Summarize(GlobalCase[] rows)
    {
        GlobalError Error(Func<GlobalEstimate, double> get)
        {
            var errors = rows.Select(r => get(r.Estimate) - r.Truth).ToArray();
            return new(errors.Average(), Math.Sqrt(errors.Average(x => x * x)));
        }
        int naive = rows.Count(r => r.NaiveHit);
        int aware = rows.Count(r => r.AwareHit);
        return new(rows.Length, naive, aware, (double)naive / rows.Length, (double)aware / rows.Length,
            rows[0].Estimate.Naive.ExpectedCoverage, rows[0].Estimate.Aware.ExpectedCoverage,
            Error(e => e.Mean), Error(e => e.UniformMean), Error(e => e.SparseMean));
    }

    public static GlobalDecision Review(GlobalProtocol p, GlobalCase[] rows)
    {
        if (rows is null || rows.Length != checked(p.Count * 4) || p.Count < 2 ||
            rows.Any(r => r?.Estimate is null))
            throw new ArgumentException("Expected four cells per seed.");
        var index = rows.ToDictionary(r => (r.Seed, r.Slabs, r.OffsetSd));
        var seeds = Enumerable.Range(p.FirstSeed, p.Count).ToArray();
        GlobalCase At(int seed, int k, double tau) => index.TryGetValue((seed, k, tau), out var row)
            ? row : throw new ArgumentException("Missing geometry or offset condition.");
        foreach (int seed in seeds)
        {
            var target = At(seed, 1, 0).Truth;
            foreach (int k in new[] { 1, 4 })
            foreach (double tau in new[] { 0, p.OffsetSd })
            {
                var row = At(seed, k, tau);
                double sigma = k == 1 ? p.ColumnSd : p.FourSd;
                var e = row.Estimate;
                if (row.Scene != p.Scenes[(seed - p.FirstSeed) % p.Scenes.Length] ||
                    row.Truth != target || target is not (>= 0 and <= 1) || row.IndependentSd != sigma ||
                    row.ObservationSha256 is not { Length: 64 } || !row.ObservationSha256.All(char.IsAsciiHexDigit) ||
                    e.Mean is not (>= -4 and <= 5) || e.UniformMean is not (>= 0 and <= 1) ||
                    e.SparseMean is not (>= 0 and <= 1) ||
                    e != GlobalInference.WithIntervals(e.Mean, p.Side * p.Side * k, sigma, tau,
                        e.UniformMean, e.SparseMean))
                    throw new ArgumentException("Inconsistent global measurement cell.");
            }
            double Shift(int k) => At(seed, k, p.OffsetSd).Estimate.Mean - At(seed, k, 0).Estimate.Mean;
            if (Math.Abs(Shift(1) - Shift(4)) > 1e-12)
                throw new ArgumentException("Unpaired calibration shift.");
        }

        bool Within(double x) => p.CoverageFloor <= x && x <= p.CoverageCeiling;
        GlobalScreen Screen(int slabs)
        {
            var clean = seeds.Select(s => At(s, slabs, 0)).ToArray();
            var shifted = seeds.Select(s => At(s, slabs, p.OffsetSd)).ToArray();
            var control = Summarize(clean);
            var challenge = Summarize(shifted);
            var gains = shifted.Select(r => (r.AwareHit ? 1d : 0d) - (r.NaiveHit ? 1d : 0d)).ToArray();
            var (lower, upper) = PairedGain.Bootstrap(gains, p.Resamples, p.BootstrapSeed);
            return new(slabs, control, challenge, new(gains.Average(), lower, upper),
                clean.All(r => r.Estimate.Naive == r.Estimate.Aware) && Within(control.AwareCoverage),
                Within(challenge.AwareCoverage),
                Math.Abs(challenge.NaiveCoverage - challenge.ExpectedNaive) <= p.NaiveTolerance,
                lower > p.GainFloor);
        }

        var column = Screen(1);
        var four = Screen(4);
        return new(column.Passed && four.Passed, column, four);
    }
}
