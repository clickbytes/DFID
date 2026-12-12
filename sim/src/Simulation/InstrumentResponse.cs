using DFID.Sim.Application;
using DFID.Sim.Core;

namespace DFID.Sim.Simulation;

public sealed class InstrumentResponse : IInstrumentResponse
{
    public DetectorImage Capture(Observation input, InstrumentSettings settings, int pair, Response effect)
    {
        bool Active(Response single) => effect == Response.Combined || effect == single;
        int bin = Active(Response.Sampling) ? settings.Bin : 1;
        double wing = Active(Response.Psf) ? settings.PsfWingFraction : 0;
        var expected = Integrate(input, bin, wing, settings.ElectronsPerUnit);
        int seed = settings.FirstSeed + pair;
        var photons = new Random(1000 + seed);
        var electronics = new Random(2000 + seed);
        var mask = new Random(3000 + seed);
        double gain = Active(Response.Drift)
            ? 1 + (settings.EndGain - 1) * pair / (settings.Pairs - 1) : 1;
        var raw = new double?[expected.Length];
        var calibrated = new double?[expected.Length];
        for (int i = 0; i < expected.Length; i++)
        {
            double charge = Active(Response.Poisson) ? Poisson(photons, expected[i]) : expected[i];
            if (Active(Response.Read)) charge += settings.ReadSd * StandardNormal(electronics);
            if (Active(Response.Missing) && mask.NextDouble() < settings.MissingFraction) continue;
            raw[i] = gain * charge;
            calibrated[i] = raw[i] / gain;
        }
        return new(input.Side / bin, gain, expected, raw, calibrated);
    }

    // A clamped boundary returns outward flux to its edge pixel. Integrate by summing blocks.
    private static double[] Integrate(Observation source, int bin, double wing, double scale)
    {
        int n = source.Side, width = n / bin;
        double At(int x, int y) => source.Columns[Math.Clamp(y, 0, n - 1) * n + Math.Clamp(x, 0, n - 1)];
        var sums = new double[width * width];
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            double neighbors = At(x - 1, y) + At(x + 1, y) + At(x, y - 1) + At(x, y + 1);
            sums[y / bin * width + x / bin] += scale * ((1 - wing) * At(x, y) + wing * neighbors / 4);
        }
        return sums;
    }

    // Supported inputs bound the expected charge by 9 * 4 * 4^2 = 576 electrons.
    private static int Poisson(Random rng, double mean)
    {
        double product = 1, threshold = Math.Exp(-mean);
        int count = 0;
        while ((product *= rng.NextDouble()) > threshold) count++;
        return count;
    }

    private static double StandardNormal(Random rng) =>
        Math.Sqrt(-2 * Math.Log(1 - rng.NextDouble())) * Math.Cos(Math.Tau * rng.NextDouble());
}
