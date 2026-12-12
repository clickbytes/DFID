namespace DFID.Sim.Simulation;

/// <summary>Independent truth buffers for component accounting. Keep these out of inference.</summary>
public sealed record VolumeComponents(double[] Background, double[] DiffuseCloud, double[] CompactCloud, double[] Filament);

/// <summary>Dimensionless test density sampled inside a fictional one-light-year cube.</summary>
public static class VolumeGenerator
{
    private static void CheckSide(int side)
    {
        if (side is not (16 or 32 or 64 or 128))
            throw new ArgumentException("Expected 16, 32, 64 or 128 cells per side.");
    }

    /// <summary>Return density at emission, indexed by (z * side + y) * side + x. Zero z is nearest.</summary>
    public static double[] Generate(string scenario, int side, int seed, double distanceLy, double receptionYear)
    {
        CheckSide(side);
        var planes = VolumePlanes.Create(scenario, side, seed, distanceLy, receptionYear);
        int pixels = side * side;
        var field = new double[pixels * side];
        for (int z = 0; z < side; z++)
            planes.Fill(z, field.AsSpan(z * pixels, pixels));
        return field;
    }

    public static VolumeComponents Components(int side, int seed)
    {
        CheckSide(side);
        int size = side * side * side;
        var parts = new VolumeComponents(new double[size], new double[size], new double[size], new double[size]);
        VolumePlanes.Create("multi-component", side, seed, 1000, 0).PopulateComponents(parts);
        return parts;
    }

    /// <summary>One mean per sightline per equal depth slab. Null marks a missing measurement.</summary>
    public static double?[] Observe(double[] density, int side, int slabs, int seed, double noise, double missingFraction)
    {
        CheckSide(side);
        int pixels = side * side;
        if (density is null || density.Length != pixels * side)
            throw new ArgumentException("Invalid volume length.");
        CheckMeasurement(slabs, noise, missingFraction);
        var means = new double[pixels * slabs];
        int depth = side / slabs;
        for (int slab = 0; slab < slabs; slab++)
        {
            int start = slab * pixels;
            for (int z = slab * depth; z < (slab + 1) * depth; z++)
            {
                int offset = z * pixels;
                for (int i = 0; i < pixels; i++)
                {
                    double value = density[offset + i];
                    if (value is not (>= 0 and <= 1))
                        throw new ArgumentException("Densities must be finite and in [0,1].");
                    means[start + i] += value;
                }
            }
            for (int i = 0; i < pixels; i++) means[start + i] /= depth;
        }
        return ReadMeans(means, side, slabs, seed, noise, missingFraction);
    }

    private static void CheckMeasurement(int slabs, double noise, double missingFraction)
    {
        if (slabs is not (1 or 4) ||
            !(noise >= 0 && noise <= double.MaxValue / 16 && missingFraction is >= 0 and <= 1))
            throw new ArgumentException("Invalid slab count, noise SD or missing fraction.");
    }

    /// <summary>Apply noise and independent masking to noiseless means in slab,y,x order.</summary>
    public static double?[] ReadMeans(double[] means, int side, int slabs, int seed, double noise, double missingFraction)
    {
        VolumePlanes.CheckSide(side);
        CheckMeasurement(slabs, noise, missingFraction);
        if (means is null || means.Length != side * side * slabs)
            throw new ArgumentException("Expected one mean for each slab and sightline.");
        var normal = new VolumeStream(FormattableString.Invariant($"noise/{side}/{slabs}"), seed);
        var mask = new VolumeStream(FormattableString.Invariant($"mask/{side}/{slabs}"), seed);
        var result = new double?[means.Length];
        for (int i = 0; i < means.Length; i++)
        {
            if (means[i] is not (>= 0 and <= 1))
                throw new ArgumentException("Means must be finite and in [0,1].");
            // Keep the draw aligned even for censored samples.
            double error = noise == 0 ? 0 : noise * normal.Normal();
            if (mask.Unit() >= missingFraction) result[i] = means[i] + error;
        }
        return result;
    }
}
