using DFID.Sim.Application;
using static DFID.Sim.Application.ResolutionStudy;

namespace DFID.Sim.Simulation;

public static class DepthWitnessCases
{
    private static double?[] Project(string profile, int slabs)
    {
        int side = profile.Length;
        var cube = new double[side*side*side];
        for (int z = 0; z < side; z++)
            Array.Fill(cube, (double)(profile[z] - '0'), z*side*side, side*side);
        return VolumeGenerator.Observe(cube, side, slabs, 0, 0, 0);
    }

    public static IEnumerable<DepthWitness> Generate()
    {
        foreach (int side in Sides)
        foreach (int slabs in new[] {1, 4})
        foreach (double q in new[] {0, 0.25, 0.5, 1})
        {
            int thickness = side / slabs;
            var (near, far) = VolumeInference.Alternatives(thickness, q);
            string Repeat(double[] block) => string.Concat(Enumerable.Repeat(
                new string(block.Select(x => x switch { 0 => '0', 1 => '1',
                    _ => throw new InvalidOperationException("Expected a binary witness.") }).ToArray()), slabs));
            string a = Repeat(near), b = Repeat(far);
            bool exact = Project(a, slabs).All(x => x == q) && Project(b, slabs).All(x => x == q);
            double distance = a.Zip(b).Count(pair => pair.First != pair.Second) / (double)side;
            yield return new(side, slabs, q, CountProfiles(thickness, (int)(q*thickness), slabs).ToString(),
                a, b, distance, exact);
        }
    }

    public static bool Distinguishable(DepthWitness pair)
    {
        var a = Project(pair.Near, 4);
        var b = Project(pair.Far, 4);
        int pixels = pair.Side * pair.Side;
        return Enumerable.Range(0, pixels).All(i => Enumerable.Range(0, 4).Any(k =>
            a[k*pixels + i] is double x && b[k*pixels + i] is double y && x != y));
    }
}
