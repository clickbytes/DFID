using DFID.Sim.Application;

namespace DFID.Sim.Simulation;

public static class NoiseCases
{
    public static IEnumerable<NoiseScore> Generate() =>
        Generate(NoiseStudy.Seeds, NoiseStudy.NoiseLevels, NoiseStudy.FieldBudget);

    public static IEnumerable<NoiseScore> Generate(IEnumerable<int> seeds,
        IReadOnlyList<double> noiseLevels, double fieldBudget)
        => Generate(VolumeStudy.Scenes, seeds, noiseLevels, fieldBudget,
            (scene, seed) => VolumeGenerator.Generate(scene, ResolutionStudy.TruthSide, seed, 1000, 0));

    internal static IEnumerable<NoiseScore> Generate(IEnumerable<string> scenes, IEnumerable<int> seeds,
        IReadOnlyList<double> noiseLevels, double fieldBudget, Func<string, int, double[]> generateTruth)
    {
        foreach (string scene in scenes)
        foreach (int seed in seeds)
        {
            var truth = generateTruth(scene, seed);
            foreach (int side in ResolutionStudy.Sides)
            {
                var coarse = ResolutionCases.Bin(truth, side);
                foreach (int slabs in new[] {1, 4})
                {
                    var exact = VolumeGenerator.Observe(coarse, side, slabs, seed, 0, 0)
                        .Select(value => value!.Value).ToArray();
                    foreach (double referenceSd in noiseLevels)
                    {
                        var (exposure, sd) = NoiseStudy.Allocation(side, slabs, referenceSd, fieldBudget);
                        var readings = VolumeGenerator.ReadMeans(exact, side, slabs, seed, sd, 0);
                        var estimate = VolumeInference.Infer(side, slabs, readings, sd);
                        double rmse = ResolutionStudy.Score(truth, estimate.Mean, side, side, slabs);
                        yield return new(scene, seed, side, slabs, referenceSd, exposure, sd, rmse);
                    }
                }
            }
        }
    }
}
