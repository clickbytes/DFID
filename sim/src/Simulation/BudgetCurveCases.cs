using DFID.Sim.Application;

namespace DFID.Sim.Simulation;

public static class BudgetCurveCases
{
    public static IEnumerable<CurveCase> Generate(BudgetCurveProtocol p, Func<double?[], string> digest)
    {
        var arms = p.Allocations();
        foreach (int seed in Enumerable.Range(p.FirstSeed, p.Count))
        foreach (string scene in p.Scenes)
        {
            var truth = VolumeGenerator.Generate(scene, p.Side, seed, p.DistanceLy, p.ReceptionYear);
            foreach (var arm in arms)
            {
                // Noise streams depend on side, K and seed, never budget or scene.
                int k = arm.Slabs;
                double sd = arm.NoiseSd;
                var readings = VolumeGenerator.Observe(truth, p.Side, k, seed, sd, 0);
                var hash = digest(readings);
                var uniform = VolumeInference.Infer(p.Side, k, readings, sd);
                if (digest(readings) != hash) throw new InvalidOperationException("Uniform estimator mutated input.");
                var sparse = SparseInference.Infer(p.Side, k, readings, sd);
                if (digest(readings) != hash) throw new InvalidOperationException("Sparse estimator mutated input.");
                yield return new(seed, scene, k, arm.BudgetPerRay, sd, hash,
                    sparse.Weight ?? throw new InvalidOperationException("Missing fit."),
                    DepthScore.Evaluate(p.Side, k, truth, uniform).VoxelRmse,
                    DepthScore.Evaluate(p.Side, k, truth, sparse.Estimate).VoxelRmse);
            }
        }
    }
}
