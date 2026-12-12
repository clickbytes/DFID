namespace DFID.Sim.Application;

public record CoverageProtocol(string Schema, int Side, string[] Scenes, int FirstSeed, int Count,
    double DistanceLy, double ReceptionYear, double Sd, double LowerAcceptance, double UpperAcceptance,
    int BootstrapSeed, int Resamples);

public record IntervalCounts(int Total, int PosteriorHits, int ConfidenceHits, int Empty)
{
    public double? PosteriorCoverage => Total == 0 ? null : (double)PosteriorHits / Total;
    public double? ConfidenceCoverage => Total == 0 ? null : (double)ConfidenceHits / Total;
    public double? EmptyFraction => Total == 0 ? null : (double)Empty / Total;

    public static IntervalCounts Combine(IEnumerable<IntervalCounts> buckets)
    {
        int n = 0, p = 0, c = 0, e = 0;
        foreach (var b in buckets)
        {
            n += b.Total;
            p += b.PosteriorHits;
            c += b.ConfidenceHits;
            e += b.Empty;
        }
        return new(n, p, c, e);
    }
}

public record CoverageCase(int Seed, string Scene, string Condition, double Sd, int Slabs,
    double VoxelRmse, IntervalCounts BelowPointZeroOne, IntervalCounts Remaining)
{
    public IntervalCounts All => IntervalCounts.Combine([BelowPointZeroOne,Remaining]);
}

public record CoverageGain(double Mean, double Lower95, double Upper95);
public record CoverageSummary(string Condition, double Sd, int Slabs, bool Passed,
    IntervalCounts All, IntervalCounts BelowPointZeroOne, IntervalCounts Remaining,
    Dictionary<string,IntervalCounts> ByScene, CoverageGain? StructuredGain);

public static class CoverageAudit
{
    private sealed class Counter
    {
        private int total, posterior, confidence, empty;
        internal void Add(double mean, double lo, double hi, MeasurementInterval set)
        {
            total++;
            if (mean >= lo && mean <= hi) posterior++;
            if (set.Contains(mean) == true) confidence++;
            if (set.Status == "EMPTY") empty++;
        }
        internal IntervalCounts Result() => new(total,posterior,confidence,empty);
    }

    public static CoverageCase Score(int seed, string scene, string condition, int side, int slabs,
        double sd, double[] truth, double?[] observed, VolumeEstimate estimate)
    {
        int area = side * side, thickness = side / slabs;
        var small = new Counter();
        var remaining = new Counter();
        double squared = 0;
        for (int j = 0; j < area * slabs; j++)
        {
            if (observed[j] is not double reading || estimate.Mean[j] is not double m ||
                estimate.Lower95[j] is not double lo || estimate.Upper95[j] is not double hi)
                throw new InvalidOperationException("Coverage study requires complete data.");
            double target = 0;
            int first = j / area * thickness * area + j % area;
            for (int z = 0; z < thickness; z++)
            {
                double value = truth[first + z * area];
                target += value;
                squared += (value - m) * (value - m);
            }
            target /= thickness;
            var set = MeasurementInterval.From(reading, sd);
            (target < .01 ? small : remaining).Add(target, lo, hi, set);
        }
        return new(seed,scene,condition,sd,slabs,Math.Sqrt(squared / truth.Length),small.Result(),remaining.Result());
    }

    public static CoverageSummary[] Evaluate(CoverageProtocol p, CoverageCase[] rows)
    {
        var conditions = new (string Name,int Slabs,double Sd)[]
            { ("column",1,p.Sd), ("four",4,p.Sd), ("matched",4,2*p.Sd) };
        var index = rows.ToDictionary(r => (r.Seed,r.Scene,r.Condition));
        var seeds = Enumerable.Range(p.FirstSeed,p.Count).ToArray();
        if (index.Count != p.Count * p.Scenes.Length * conditions.Length)
            throw new InvalidOperationException("Incomplete coverage design.");
        return conditions.Select(c =>
        {
            var cells = seeds.SelectMany(s => p.Scenes.Select(scene => index[(s,scene,c.Name)])).ToArray();
            if (cells.Any(r => r.Slabs != c.Slabs || r.Sd != c.Sd || r.All.Total != c.Slabs * p.Side * p.Side))
                throw new InvalidOperationException("Unexpected coverage arm.");
            CoverageGain? gain = null;
            if (c.Slabs == 4)
            {
                var differences = seeds.Select(s => p.Scenes.Where(scene => scene != "uniform")
                    .Average(scene => index[(s,scene,"column")].VoxelRmse - index[(s,scene,c.Name)].VoxelRmse)).ToArray();
                var (lower,upper) = PairedGain.Bootstrap(differences, p.Resamples, p.BootstrapSeed);
                gain = new(differences.Average(), lower, upper);
            }
            // Common size and no missing data: pooled coverage equals the average of seed means.
            var all = IntervalCounts.Combine(cells.Select(x => x.All));
            bool pass = all.ConfidenceCoverage >= p.LowerAcceptance && all.ConfidenceCoverage <= p.UpperAcceptance;
            return new CoverageSummary(c.Name,c.Sd,c.Slabs,pass,all,
                IntervalCounts.Combine(cells.Select(r => r.BelowPointZeroOne)),
                IntervalCounts.Combine(cells.Select(r => r.Remaining)),
                cells.GroupBy(r => r.Scene).ToDictionary(g => g.Key,g => IntervalCounts.Combine(g.Select(x => x.All))),
                gain);
        }).ToArray();
    }
}
