namespace DFID.Sim.Application;

public sealed record BudgetCurveProtocol(string Schema, int Side, string[] Scenes, int FirstSeed, int Count,
    double DistanceLy, double ReceptionYear, double ReferenceSd, double Setup, double ReadFraction,
    double ColumnBudget, double[] FourBudgets, int BootstrapSeed, int Resamples, double FamilyQuantile)
{
    public BudgetAllocation[] Allocations()
    {
        var cost = new ObservationBudget(ReferenceSd, Setup, ReadFraction);
        return [cost.Allocate(1, ColumnBudget), .. FourBudgets.Select(b => cost.Allocate(4, b))];
    }
}

public sealed record CurveCase(int Seed, string Scene, int Slabs, double Budget, double Sd,
    string ObservationSha256, double Weight, double UniformRmse, double SparseRmse);
public sealed record CurvePoint(double Budget, double Gain, double Lower95, Dictionary<string, double> ByScene);
public sealed record EstimatorCurve(CurvePoint[] Points, double[] Qualifying, double? FirstQualifying);
public sealed record BudgetCurveResult(double CriticalValue, EstimatorCurve Uniform, EstimatorCurve Sparse);

public static class BudgetCurveStudy
{
    private sealed record Contrast(double Budget, double[] Gains, Dictionary<string, double> ByScene)
    {
        internal double Mean { get; } = Gains.Average();
    }

    // One draw of entire seed vectors preserves dependence between both estimators and every budget.
    private static double JointCritical(BudgetCurveProtocol p, Contrast[] family)
    {
        var random = new Random(p.BootstrapSeed);
        var maxima = new double[p.Resamples];
        var draw = new int[p.Count];
        for (int b = 0; b < p.Resamples; b++)
        {
            for (int i = 0; i < p.Count; i++) draw[i] = random.Next(p.Count);
            double maximum = double.NegativeInfinity;
            foreach (var contrast in family)
            {
                double sum = 0;
                foreach (int i in draw) sum += contrast.Gains[i];
                maximum = Math.Max(maximum, sum / p.Count - contrast.Mean);
            }
            maxima[b] = maximum;
        }
        Array.Sort(maxima);
        double position = p.FamilyQuantile * (maxima.Length - 1);
        int j = (int)position;
        return Math.Max(0, maxima[j] + (position - j) * (maxima[j + 1] - maxima[j]));
    }

    public static BudgetCurveResult Review(BudgetCurveProtocol p, CurveCase[] rows)
    {
        if (p.Count < 2 || p.Resamples < 2 || p.FamilyQuantile != .95 ||
            !p.Scenes.SequenceEqual(VolumeStudy.Scenes) || p.FourBudgets.Length != 9 ||
            !p.FourBudgets.SequenceEqual(p.FourBudgets.Distinct().Order()) ||
            rows.Length != checked(p.Count * p.Scenes.Length * (1 + p.FourBudgets.Length)))
            throw new ArgumentException("Expected a complete paired budget grid.");
        var seeds = Enumerable.Range(p.FirstSeed, p.Count).ToArray();
        var index = rows.ToDictionary(r => (r.Seed, r.Scene, r.Slabs, r.Budget));
        foreach (var arm in p.Allocations())
        foreach (int seed in seeds)
        foreach (string scene in p.Scenes)
        {
            if (!index.TryGetValue((seed, scene, arm.Slabs, arm.BudgetPerRay), out var r) ||
                r.Sd != arm.NoiseSd || r.Weight is not (>= 0 and <= 1) ||
                r.UniformRmse is not (>= 0 and <= 1) || r.SparseRmse is not (>= 0 and <= 1) ||
                r.ObservationSha256 is not { Length: 64 } || !r.ObservationSha256.All(char.IsAsciiHexDigit))
                throw new ArgumentException("Missing or invalid budget cell.");
        }

        string[] structured = p.Scenes.Where(s => s != "uniform").ToArray();
        Contrast Compute(double budget, Func<CurveCase, double> rmse)
        {
            double Gain(int seed, string scene) =>
                rmse(index[(seed, scene, 1, p.ColumnBudget)]) - rmse(index[(seed, scene, 4, budget)]);
            return new(budget, seeds.Select(seed => structured.Average(scene => Gain(seed, scene))).ToArray(),
                p.Scenes.ToDictionary(scene => scene, scene => seeds.Average(seed => Gain(seed, scene))));
        }
        var uniform = p.FourBudgets.Select(b => Compute(b, row => row.UniformRmse)).ToArray();
        var sparse = p.FourBudgets.Select(b => Compute(b, row => row.SparseRmse)).ToArray();
        double q = JointCritical(p, [.. uniform, .. sparse]);
        EstimatorCurve Summarize(Contrast[] contrasts)
        {
            var points = contrasts.Select(c => new CurvePoint(c.Budget, c.Mean, c.Mean - q, c.ByScene)).ToArray();
            var budgets = points.Where(c => c.Lower95 > 0).Select(c => c.Budget).ToArray();
            return new(points, budgets, budgets.Length == 0 ? null : budgets[0]);
        }
        return new(q, Summarize(uniform), Summarize(sparse));
    }
}
