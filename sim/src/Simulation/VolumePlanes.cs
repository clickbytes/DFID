namespace DFID.Sim.Simulation;

/// <summary>Random access to analytic z planes. Prepared profiles use at most quadratic storage.</summary>
public sealed class VolumePlanes
{
    private delegate void AddPlane(int z, Span<double> pixels);

    private readonly int side;
    private readonly double background;
    private readonly AddPlane[] components;

    private VolumePlanes(int side, double background, params AddPlane[] components)
    {
        this.side = side;
        this.background = background;
        this.components = components;
    }

    internal static void CheckSide(int side)
    {
        if (side is not (16 or 32 or 64 or 128 or 256))
            throw new ArgumentException("Expected 16, 32, 64, 128 or 256 cells per side.");
    }

    public static VolumePlanes Create(string scenario, int side, int seed, double distanceLy, double receptionYear)
    {
        CheckSide(side);
        var centreEmission = receptionYear - distanceLy;
        if (!(distanceLy > 0.5 && double.IsFinite(centreEmission)))
            throw new ArgumentException("Expected a finite emission epoch and an observer outside the cube.");
        var shape = new VolumeStream("shape/" + scenario, seed);
        double Between(double a, double b) => a + (b - a) * shape.Unit();
        double Center() => Between(-0.09, 0.09);
        switch (scenario)
        {
            case "uniform":
                return new(side, Between(0.25, 0.75));
            case "gaussian-cloud":
            case "moving-cloud":
                return new(side, 0,
                    Cloud(side, Center(), Center(), Center(), Between(0.10, 0.15), Between(0.7, 1),
                        scenario == "moving-cloud" ? 0.0001 : 0, centreEmission));
            case "overlapping-clouds":
                double x = Center(), y = Center();
                return new(side, 0,
                    Cloud(side, x - 0.04, y, Between(-0.24, -0.16), 0.10, 0.52),
                    Cloud(side, x + 0.04, y, Between(0.16, 0.24), 0.11, 0.48));
            case "filaments":
                return new(side, 0,
                    Filament(side, Between(0, Math.Tau), -0.14, 0.5),
                    Filament(side, Between(0, Math.Tau), 0.14, 0.5));
            case "multi-component":
                return new(side, 0.05,
                    Cloud(side, Center(), Center(), Center(), 0.23, 0.25),
                    Cloud(side, Center() - 0.15, Center(), Center() + 0.14, 0.07, 0.40),
                    Filament(side, Math.Tau * shape.Unit(), -0.1, 0.30));
            default:
                throw new ArgumentException("Unknown volume scenario.");
        }
    }

    /// <summary>Overwrite exactly side² cells in row-major y,x order. Zero z is nearest.</summary>
    public void Fill(int z, Span<double> destination)
    {
        if (z < 0 || z >= side || destination.Length != side * side)
            throw new ArgumentException("Expected a valid depth index and exactly one plane of storage.");
        destination.Fill(background);
        foreach (var add in components) add(z, destination);
    }

    // Only the dense component diagnostic needs individual buffers. All start zeroed.
    internal void PopulateComponents(VolumeComponents parts)
    {
        Array.Fill(parts.Background, background);
        int pixels = side * side;
        for (int z = 0; z < side; z++)
        {
            components[0](z, parts.DiffuseCloud.AsSpan(z * pixels, pixels));
            components[1](z, parts.CompactCloud.AsSpan(z * pixels, pixels));
            components[2](z, parts.Filament.AsSpan(z * pixels, pixels));
        }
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
    private static AddPlane Cloud(int n, double x0, double y0, double z0, double sigma,
        double amplitude, double speed = 0, double centreEmission = 0)
    {
        int stride = speed == 0 ? 0 : n;
        var px = new double[stride == 0 ? n : n*n];
        var py = new double[n];
        var pz = new double[n];
        Profile(py, y0, sigma);
        Profile(pz, z0, sigma);
        for (int z = 0; z < px.Length / n; z++)
        {
            double year = centreEmission - Offset(z, n);
            Profile(px.AsSpan(z*n, n), x0 + speed * (year + 1000), sigma);
        }

        return (z, plane) =>
        {
            int start = z * stride;
            for (int y = 0; y < n; y++)
            {
                double scale = amplitude * py[y] * pz[z];
                int row = y * n;
                for (int x = 0; x < n; x++) plane[row + x] += scale * px[start + x];
            }
        };
    }

    // Store two sets of cross sections per ribbon, indexed by y. No volume-sized scratch.
    private static AddPlane Filament(int n, double phase, double depth, double amplitude)
    {
        var px = new double[n*n];
        var pz = new double[n*n];
        for (int y = 0; y < n; y++)
        {
            double angle = Math.Tau * Offset(y, n) + phase;
            Profile(px.AsSpan(y*n, n), 0.21 * Math.Sin(angle), 0.055);
            Profile(pz.AsSpan(y*n, n), depth + 0.08 * Math.Cos(angle), 0.055);
        }

        return (z, plane) =>
        {
            for (int y = 0; y < n; y++)
            {
                int row = y * n;
                double scale = amplitude * pz[row + z];
                for (int x = 0; x < n; x++) plane[row + x] += scale * px[row + x];
            }
        };
    }
}
