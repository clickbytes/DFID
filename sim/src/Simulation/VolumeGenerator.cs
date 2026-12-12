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
        var centreEmission = receptionYear - distanceLy;
        if (!(distanceLy > 0.5 && double.IsFinite(centreEmission)))
            throw new ArgumentException("Expected a finite emission epoch and an observer outside the cube.");
        var shape = new VolumeStream("shape/" + scenario, seed);
        double Between(double a, double b) => a + (b - a) * shape.Unit();
        double Center() => Between(-0.09, 0.09);
        var field = new double[side * side * side];
        switch (scenario)
        {
            case "uniform":
                Array.Fill(field, Between(0.25, 0.75));
                break;
            case "gaussian-cloud":
            case "moving-cloud":
                AddCloud(field, side, Center(), Center(), Center(), Between(0.10, 0.15), Between(0.7, 1),
                    scenario == "moving-cloud" ? 0.0001 : 0, centreEmission);
                break;
            case "overlapping-clouds":
                double x = Center(), y = Center();
                AddCloud(field, side, x - 0.04, y, Between(-0.24, -0.16), 0.10, 0.52, 0, centreEmission);
                AddCloud(field, side, x + 0.04, y, Between(0.16, 0.24), 0.11, 0.48, 0, centreEmission);
                break;
            case "filaments":
                AddFilament(field, side, Between(0, Math.Tau), -0.14, 0.5);
                AddFilament(field, side, Between(0, Math.Tau), 0.14, 0.5);
                break;
            case "multi-component":
                // Accumulate in place. Only diagnostics need four separate fields.
                PopulateComponents(new(field, field, field, field), side, shape);
                break;
            default:
                throw new ArgumentException("Unknown volume scenario.");
        }
        return field;
    }

    public static VolumeComponents Components(int side, int seed)
    {
        CheckSide(side);
        int size = side * side * side;
        var parts = new VolumeComponents(new double[size], new double[size], new double[size], new double[size]);
        PopulateComponents(parts, side, new VolumeStream("shape/multi-component", seed));
        return parts;
    }

    private static void PopulateComponents(VolumeComponents parts, int side, VolumeStream shape)
    {
        double Center() => -0.09 + 0.18 * shape.Unit();
        Array.Fill(parts.Background, 0.05);
        AddCloud(parts.DiffuseCloud, side, Center(), Center(), Center(), 0.23, 0.25, 0, 0);
        AddCloud(parts.CompactCloud, side, Center() - 0.15, Center(), Center() + 0.14, 0.07, 0.40, 0, 0);
        AddFilament(parts.Filament, side, Math.Tau * shape.Unit(), -0.1, 0.30);
    }

    private static double Offset(int i, int side) => (i + 0.5) / side - 0.5;

    private static void Profile(Span<double> axis, double center, double sigma)
    {
        for (int i = 0; i < axis.Length; i++)
        {
            double delta = (Offset(i, axis.Length) - center) / sigma;
            axis[i] = Math.Exp(-0.5 * delta * delta);
        }
    }

    // Transverse speed in ly/year. The centre at year -1000 is x0. Each depth has its own epoch.
    private static void AddCloud(double[] field, int n, double x0, double y0, double z0, double sigma,
        double amplitude, double speed, double centreEmission)
    {
        Span<double> px = stackalloc double[n], py = stackalloc double[n], pz = stackalloc double[n];
        Profile(py, y0, sigma);
        Profile(pz, z0, sigma);
        for (int z = 0; z < n; z++)
        {
            double year = centreEmission - Offset(z, n);
            if (z == 0 || speed != 0) Profile(px, x0 + speed * (year + 1000), sigma);
            for (int y = 0; y < n; y++)
            {
                double scale = amplitude * py[y] * pz[z];
                int row = (z * n + y) * n;
                for (int x = 0; x < n; x++) field[row + x] += scale * px[x];
            }
        }
    }

    // A ribbon along y with a curved centre line and Gaussian cross section in the x-z plane.
    private static void AddFilament(double[] field, int n, double phase, double depth, double amplitude)
    {
        Span<double> px = stackalloc double[n], pz = stackalloc double[n];
        for (int y = 0; y < n; y++)
        {
            double angle = Math.Tau * Offset(y, n) + phase;
            Profile(px, 0.21 * Math.Sin(angle), 0.055);
            Profile(pz, depth + 0.08 * Math.Cos(angle), 0.055);
            for (int z = 0; z < n; z++)
            {
                double scale = amplitude * pz[z];
                int row = (z * n + y) * n;
                for (int x = 0; x < n; x++) field[row + x] += scale * px[x];
            }
        }
    }

    /// <summary>One mean per sightline per equal depth slab. Null marks a missing measurement.</summary>
    public static double?[] Observe(double[] density, int side, int slabs, int seed, double noise, double missingFraction)
    {
        CheckSide(side);
        int pixels = side * side;
        if (slabs is not (1 or 4) || density is null || density.Length != pixels * side ||
            !(noise >= 0 && noise <= double.MaxValue / 16 && missingFraction is >= 0 and <= 1))
            throw new ArgumentException("Invalid volume length, slab count, noise SD or missing fraction.");
        var normal = new VolumeStream(FormattableString.Invariant($"noise/{side}/{slabs}"), seed);
        var mask = new VolumeStream(FormattableString.Invariant($"mask/{side}/{slabs}"), seed);
        var result = new double?[pixels * slabs];
        var sums = new double[pixels];
        int depth = side / slabs;
        for (int slab = 0; slab < slabs; slab++)
        {
            Array.Clear(sums);
            for (int z = slab * depth; z < (slab + 1) * depth; z++)
            {
                int offset = z * pixels;
                for (int i = 0; i < pixels; i++)
                {
                    double value = density[offset + i];
                    if (value is not (>= 0 and <= 1))
                        throw new ArgumentException("Densities must be finite and in [0,1].");
                    sums[i] += value;
                }
            }
            for (int i = 0; i < pixels; i++)
            {
                // Keep the draw aligned even for censored samples.
                double error = noise == 0 ? 0 : noise * normal.Normal();
                if (mask.Unit() >= missingFraction) result[slab * pixels + i] = sums[i] / depth + error;
            }
        }
        return result;
    }
}
