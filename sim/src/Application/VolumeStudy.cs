namespace DFID.Sim.Application;

public record VolumeCase(string Scenario, int Side, double Noise, int Seed, VolumeComparison Metrics);
public record Sensitivity(double Noise, int Clusters, double ColumnRmse, double SlabRmse,
    double MeanGain, double Lower95, double Upper95, double ColumnCoverage, double SlabCoverage);
public record VolumeDecision(bool Passed, bool UniformControl, bool ProjectionControl,
    bool PositiveGainInEverySeed, Sensitivity[] Structured);

public static class VolumeStudy
{
    public static IReadOnlyList<string> Scenes { get; } = Array.AsReadOnly(new[]
        { "uniform", "gaussian-cloud", "filaments", "overlapping-clouds", "moving-cloud", "multi-component" });
    public static IReadOnlyList<int> Sizes { get; } = Array.AsReadOnly(new[] {16,32,64,128});
    public static IReadOnlyList<double> Noise { get; } = Array.AsReadOnly(new[] {0,.01,.05,.10,.25});
    public const int FirstSeed = 42000, Clusters = 10;

    private static bool Valid(VolumeMetrics m, int count) =>
        m.Total == count && m.Measured == count && m.SupportedFraction == 1 &&
        m.VoxelRmse is >= 0 and <= 1 && m.VoxelMae is >= 0 and <= 1 &&
        m.SlabRmse is >= 0 and <= 1 && m.SlabCoverage95 is >= 0 and <= 1 &&
        m.MaxReprojectionError is double e && double.IsFinite(e) && e >= 0 &&
        m.MeanIntervalWidth is >= 0 and <= 1;

    private static bool Valid(VolumeCase c) => Scenes.Contains(c.Scenario) && Sizes.Contains(c.Side) &&
        Noise.Contains(c.Noise) && c.Seed >= FirstSeed && c.Seed < FirstSeed + Clusters &&
        Valid(c.Metrics.Column, c.Side*c.Side) && Valid(c.Metrics.Slabs, 4*c.Side*c.Side) &&
        c.Metrics.VoxelRmseGain == c.Metrics.Column.VoxelRmse - c.Metrics.Slabs.VoxelRmse;

    // One sampling unit spans the same seed across all scenes and sides.
    public static VolumeDecision Review(IReadOnlyCollection<VolumeCase> cases)
    {
        if (cases.Count != 1200 || cases.Any(c => !Valid(c)) ||
            cases.DistinctBy(c => (c.Scenario,c.Side,c.Noise,c.Seed)).Count() != cases.Count)
            throw new InvalidOperationException("The paired matrix must be complete.");
        var clean = cases.Where(c => c.Noise == 0).ToArray();
        bool uniform = clean.Where(c => c.Scenario == "uniform").All(c =>
            c.Metrics.Column.VoxelRmse < 1e-12 && c.Metrics.Slabs.VoxelRmse < 1e-12);
        bool projections = clean.All(c => c.Metrics.Column.MaxReprojectionError < 1e-12 &&
            c.Metrics.Slabs.MaxReprojectionError < 1e-12 &&
            c.Metrics.Column.SlabRmse < 1e-12 && c.Metrics.Slabs.SlabRmse < 1e-12 &&
            c.Metrics.MaxNestedDiscrepancy < 1e-12 && c.Metrics.ProjectionIdentityError < 1e-12);

        var structured = cases.Where(c => c.Scenario != "uniform").ToArray();
        bool positive = structured.Where(c => c.Noise == 0).GroupBy(c => c.Seed)
            .All(seed => seed.Average(c => c.Metrics.VoxelRmseGain) > 0);
        var summary = structured.GroupBy(c => c.Noise).OrderBy(g => g.Key).Select(group =>
        {
            var gains = group.GroupBy(c => c.Seed).OrderBy(g => g.Key)
                .Select(g => g.Average(c => c.Metrics.VoxelRmseGain!.Value)).ToArray();
            if (gains.Length != 10 || group.Count() != 200)
                throw new InvalidOperationException("Incomplete noise stratum.");
            var random = new Random(81937);
            var boot = new double[2000];
            for (int b = 0; b < boot.Length; b++)
            {
                double sum = 0;
                for (int i = 0; i < gains.Length; i++) sum += gains[random.Next(gains.Length)];
                boot[b] = sum / gains.Length;
            }
            Array.Sort(boot);
            double At(double p)
            {
                double pos = p * (boot.Length - 1);
                int i = (int)pos;
                return boot[i] + (pos-i) * (boot[i+1]-boot[i]);
            }
            return new Sensitivity(group.Key,gains.Length,
                group.Average(c => c.Metrics.Column.VoxelRmse!.Value),
                group.Average(c => c.Metrics.Slabs.VoxelRmse!.Value), gains.Average(), At(.025), At(.975),
                group.Average(c => c.Metrics.Column.SlabCoverage95!.Value),
                group.Average(c => c.Metrics.Slabs.SlabCoverage95!.Value));
        }).ToArray();
        return new(uniform && projections && positive, uniform, projections, positive, summary);
    }
}
