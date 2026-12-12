using DFID.Sim.Application;

namespace DFID.Sim.Simulation;

public sealed record GlobalExposure(int Seed, string Scene, int Slabs, double IndependentSd, double OffsetSd,
    double Truth, double?[] Readings);

public static class GlobalExposures
{
    // Only the generator sees the actual nuisance draw. The control and perturbed arm
    // use exactly the same per-reading noise. The two geometries have separate streams.
    public static IEnumerable<GlobalExposure> Generate(GlobalProtocol p)
    {
        foreach (int seed in Enumerable.Range(p.FirstSeed, p.Count))
        {
            string scene = p.Scenes[(seed - p.FirstSeed) % p.Scenes.Length];
            var truth = VolumeGenerator.Generate(scene, p.Side, seed, p.DistanceLy, p.ReceptionYear);
            double target = truth.Average();
            double shift = p.OffsetSd * new VolumeStream(p.OffsetStream, seed).Normal();
            foreach (int slabs in new[] { 1, 4 })
            {
                double sd = slabs == 1 ? p.ColumnSd : p.FourSd;
                var readings = VolumeGenerator.Observe(truth, p.Side, slabs, seed, sd, 0);
                var shifted = readings.Select(v => v + shift).ToArray();
                yield return new(seed, scene, slabs, sd, 0, target, readings);
                yield return new(seed, scene, slabs, sd, p.OffsetSd, target, shifted);
            }
        }
    }
}
