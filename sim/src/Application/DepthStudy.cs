namespace DFID.Sim.Application;

public sealed record DepthCondition(string Name, double Setup, double ReadFraction, double OneBudget, double FourBudget);
public sealed record DepthProtocol(string Schema, int Side, string[] Scenes, int FirstSeed, int Count,
    double DistanceLy, double ReceptionYear, double ReferenceSd, DepthCondition[] Conditions,
    int BootstrapSeed, int Resamples, double CoverageFloor, double CoverageCeiling, double UniformMargin);
public sealed record DepthCase(int Seed, string Scene, string Condition, int Slabs, double Sd,
    string ObservationSha256, double Weight, int Iterations, DepthScore Baseline, DepthScore Sparse);
public sealed record DepthSummary(double MeanRmse, IntervalScore Low, IntervalScore Other,
    Dictionary<string, double> RmseByScene);
public sealed record GeometrySummary(int Slabs, double MeanWeight, DepthSummary Baseline,
    DepthSummary Sparse, CoverageGain StructuredGain, CoverageGain UniformGain);
public sealed record ConditionSummary(string Name, GeometrySummary Column, GeometrySummary Four,
    CoverageGain BaselineDepthGain, CoverageGain SparseDepthGain);
public sealed record DepthDecision(bool Passed, bool StructuredImproved, bool UniformProtected,
    bool BothStrataCovered, ConditionSummary[] Conditions);

public static class DepthStudy
{
    private static DepthSummary Summary(DepthProtocol p, DepthCase[] rows, Func<DepthCase,DepthScore> get) =>
        new(rows.Average(r => get(r).VoxelRmse),
            IntervalScore.Pool(rows.Select(r => get(r).Low)), IntervalScore.Pool(rows.Select(r => get(r).Other)),
            p.Scenes.ToDictionary(s => s, s => rows.Where(r => r.Scene == s).Average(r => get(r).VoxelRmse)));

    private static void Check(DepthProtocol p, DepthCase row, double sd)
    {
        int count = p.Side * p.Side * row.Slabs;
        if (row.Sd != sd || row.Weight is not (>= 0 and <= 1) ||
            row.Iterations != (row.Weight is 0 or 1 ? 0 : 48) ||
            row.ObservationSha256.Length != 64 || !row.ObservationSha256.All(char.IsAsciiHexDigit) ||
            !row.Baseline.Valid(count) || !row.Sparse.Valid(count) || row.Baseline.Low.Count != row.Sparse.Low.Count)
            throw new ArgumentException("Invalid paired observation or estimate.");
    }

    public static DepthDecision Review(DepthProtocol p, DepthCase[] rows)
    {
        if (rows.Length != checked(p.Count * p.Scenes.Length * p.Conditions.Length * 2))
            throw new ArgumentException("Incomplete depth study.");
        var index = rows.ToDictionary(r => (r.Condition, r.Seed, r.Scene, r.Slabs));
        var seeds = Enumerable.Range(p.FirstSeed, p.Count).ToArray();
        var structured = p.Scenes.Where(s => s != "uniform").ToArray();

        ConditionSummary Condition(DepthCondition condition)
        {
            var cost = new ObservationBudget(p.ReferenceSd, condition.Setup, condition.ReadFraction);
            DepthCase At(int seed, string scene, int k) =>
                index.TryGetValue((condition.Name, seed, scene, k), out var row)
                    ? row : throw new ArgumentException("Missing depth study cell.");
            CoverageGain Gain(string[] scenes, Func<DepthCase, DepthCase, double> compare)
            {
                var differences = seeds.Select(s => scenes.Average(scene =>
                    compare(At(s, scene, 1), At(s, scene, 4)))).ToArray();
                var (lower, upper) = PairedGain.Bootstrap(differences, p.Resamples, p.BootstrapSeed);
                return new(differences.Average(), lower, upper);
            }
            GeometrySummary Geometry(int k)
            {
                double sd = cost.Allocate(k, k == 1 ? condition.OneBudget : condition.FourBudget).NoiseSd;
                var cells = seeds.SelectMany(s => p.Scenes.Select(scene => At(s, scene, k))).ToArray();
                foreach (var row in cells) Check(p, row, sd);
                double Compare(DepthCase column, DepthCase four)
                {
                    var r = k == 1 ? column : four;
                    return r.Baseline.VoxelRmse - r.Sparse.VoxelRmse;
                }
                return new(k, cells.Average(r => r.Weight), Summary(p, cells, r => r.Baseline),
                    Summary(p, cells, r => r.Sparse), Gain(structured, Compare), Gain(["uniform"], Compare));
            }
            return new(condition.Name, Geometry(1), Geometry(4),
                Gain(structured, (one, four) => one.Baseline.VoxelRmse - four.Baseline.VoxelRmse),
                Gain(structured, (one, four) => one.Sparse.VoxelRmse - four.Sparse.VoxelRmse));
        }

        var conditions = p.Conditions.Select(Condition).ToArray();
        // Costs never change the projection of the true field. Duplicated allocations are controls.
        foreach (var group in rows.GroupBy(r => (r.Seed, r.Scene, r.Slabs)))
        {
            if (group.Select(r => r.Baseline.Low.Count).Distinct().Count() != 1)
                throw new ArgumentException("Measurement cost changed the true density stratum.");
            foreach (var sameSd in group.GroupBy(r => r.Sd))
                if (sameSd.Select(r => r with { Condition = "" }).Distinct().Count() != 1)
                    throw new ArgumentException("Identical allocations returned different observations or scores.");
        }
        var primary = conditions.Single(x => x.Name == "matched").Four;
        bool better = primary.StructuredGain.Lower95 > 0;
        bool safe = primary.UniformGain.Lower95 >= -p.UniformMargin;
        bool Covered(IntervalScore score) => score.Coverage >= p.CoverageFloor && score.Coverage <= p.CoverageCeiling;
        bool covered = Covered(primary.Sparse.Low) && Covered(primary.Sparse.Other);
        return new(better && safe && covered, better, safe, covered, conditions);
    }
}
