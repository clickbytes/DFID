using System.Numerics;

namespace DFID.Sim.Application;

public record GridScore(string Scene, int Seed, int Slabs, int Detector, int Output, double Rmse);
public record DepthWitness(int Side, int Slabs, double Occupancy, string Count, string Near, string Far,
    double HammingFraction, bool Exact);
public record ResolutionDecision(bool FixedInvariant, bool UniformControl, bool NestedMonotone,
    bool ConsistentBenefit, bool AmbiguousInteriors, bool UniqueEndpoints, bool FewerWithFour,
    bool SensitivityControl);

public static class ResolutionStudy
{
    public const int TruthSide = 64;
    public static IEnumerable<int> Seeds => Enumerable.Range(81000, 8);
    public static IReadOnlyList<int> Sides { get; } = Array.AsReadOnly(new[] {16, 32, 64});

    // Replicate blind estimates onto the requested grid before scoring on the common truth.
    public static double Score(double[] truth, double?[] means, int detector, int output, int slabs)
    {
        if (!Sides.Contains(detector) || !Sides.Contains(output) || output < detector ||
            slabs is not (1 or 4) || means.Length != detector*detector*slabs ||
            truth.Length != TruthSide*TruthSide*TruthSide)
            throw new ArgumentException("Incompatible resolution grids.");

        var grid = new double[output*output*output];
        int scale = output / detector;
        for (int z = 0; z < output; z++)
        for (int y = 0; y < output; y++)
        for (int x = 0; x < output; x++)
        {
            int bin = (z / (output/slabs) * detector + y/scale) * detector + x/scale;
            grid[(z*output + y)*output + x] = means[bin] ??
                throw new ArgumentException("The resolution pilot requires complete observations.");
        }

        double squared = 0;
        int step = TruthSide / output;
        for (int z = 0; z < TruthSide; z++)
        for (int y = 0; y < TruthSide; y++)
        for (int x = 0; x < TruthSide; x++)
        {
            double error = truth[(z*TruthSide + y)*TruthSide + x] -
                grid[(z/step*output + y/step)*output + x/step];
            squared += error * error;
        }
        return Math.Sqrt(squared / truth.Length);
    }

    public static BigInteger CountProfiles(int thickness, int occupied, int slabs)
    {
        if (thickness < 1 || occupied < 0 || occupied > thickness || slabs < 1)
            throw new ArgumentException("Invalid binary profile.");
        BigInteger choices = 1;
        for (int i = 1; i <= occupied; i++)
            choices = choices * (thickness - i + 1) / i;
        return BigInteger.Pow(choices, slabs);
    }

    public static ResolutionDecision Review(GridScore[] scores, DepthWitness[] pairs, bool sensitivity)
    {
        const double epsilon = 1e-12;
        if (scores.Length != 480 || pairs.Length != 24 ||
            scores.Any(r => r.Rmse is not (>= 0 and <= 1)))
            throw new ArgumentException("Incomplete or invalid pilot results.");

        var errors = scores.ToDictionary(r => (r.Scene, r.Seed, r.Slabs, r.Detector, r.Output), r => r.Rmse);
        bool fixedGrid = true, nested = true, benefit = true;
        foreach (var scene in VolumeStudy.Scenes)
        foreach (int seed in Seeds)
        foreach (int k in new[] {1, 4})
        {
            double Error(int detector, int output) => errors[(scene, seed, k, detector, output)];
            double baseline = Error(16, 16);
            fixedGrid &= Sides.All(n => Math.Abs(Error(16, n) - baseline) <= epsilon);
            nested &= Error(32, 32) <= baseline + epsilon && Error(64, 64) <= Error(32, 32) + epsilon;
            if (scene != "uniform") benefit &= baseline - Error(64, 64) > epsilon;
        }

        var witnesses = pairs.ToDictionary(p => (p.Side, p.Slabs, p.Occupancy));
        bool interior = true, endpoints = true, reduced = true;
        foreach (int side in Sides)
        foreach (double q in new[] {0, 0.25, 0.5, 1})
        {
            var one = witnesses[(side, 1, q)];
            var four = witnesses[(side, 4, q)];
            foreach (var p in new[] {one, four})
            {
                if (q is 0 or 1) endpoints &= p.Exact && p.Count == "1" && p.Near == p.Far;
                else interior &= p.Exact && BigInteger.Parse(p.Count) > 1 && p.Near != p.Far;
            }
            if (q is > 0 and < 1) reduced &= BigInteger.Parse(four.Count) < BigInteger.Parse(one.Count);
        }
        return new(fixedGrid, scores.Where(r => r.Scene == "uniform").All(r => r.Rmse <= epsilon),
            nested, benefit, interior, endpoints, reduced, sensitivity);
    }
}
