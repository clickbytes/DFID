using DFID.Sim.Application;
using static DFID.Sim.Application.ResolutionStudy;

namespace DFID.Sim.Simulation;

public static class ResolutionCases
{
    // Bin the same field, preserving the emission times of its fine cells.
    internal static double[] Bin(double[] truth, int side)
    {
        if (side == TruthSide) return truth;
        int width = TruthSide / side;
        var coarse = new double[side*side*side];
        for (int z = 0; z < TruthSide; z++)
        for (int y = 0; y < TruthSide; y++)
        for (int x = 0; x < TruthSide; x++)
            coarse[(z/width*side + y/width)*side + x/width] += truth[(z*TruthSide + y)*TruthSide + x];
        for (int i = 0; i < coarse.Length; i++) coarse[i] /= width*width*width;
        return coarse;
    }

    public static IEnumerable<GridScore> Grids()
    {
        foreach (string scene in VolumeStudy.Scenes)
        foreach (int seed in Seeds)
        {
            var truth = VolumeGenerator.Generate(scene, TruthSide, seed, 1000, 0);
            foreach (int detector in Sides)
            {
                var coarse = Bin(truth, detector);
                foreach (int slabs in new[] {1, 4})
                {
                    var readings = VolumeGenerator.Observe(coarse, detector, slabs, seed, 0, 0);
                    var estimate = VolumeInference.Infer(detector, slabs, readings, 0);
                    foreach (int output in Sides.Where(n => detector == 16 || detector == n))
                        yield return new(scene, seed, slabs, detector, output,
                            Score(truth, estimate.Mean, detector, output, slabs));
                }
            }
        }
    }
}
