using System.Security.Cryptography;

internal static class NumericReference
{
    // Each array contributes mean, mean square, peak, three axis moments and a
    // spatially varying projection. Omit missing samples, preserving coordinates.
    public static double[] Describe(double[] values, int side)
    {
        int count = 0;
        double sum = 0, squares = 0, peak = double.NegativeInfinity;
        double x = 0, y = 0, z = 0, mixed = 0;
        int layers = values.Length / (side * side);
        for (int i = 0; i < values.Length; i++)
        {
            double v = values[i];
            if (double.IsNegativeInfinity(v)) continue;
            count++;
            sum += v;
            squares += v*v;
            peak = Math.Max(peak, v);
            x += v * (i % side);
            y += v * (i / side % side);
            z += v * (i / (side * side));
            mixed += v * (unchecked((uint)i * 2654435761u) >> 16);
        }
        return [sum/count, squares/count, peak, x/count/side, y/count/side, z/count/layers,
            mixed/count/65536];
    }

    public static string Mask(double?[] values) =>
        Convert.ToHexStringLower(SHA256.HashData(values.Select(v => v.HasValue ? (byte)1 : (byte)0).ToArray()));

    public static double[] Observations(double?[] values, double[] means, int side)
    {
        var visible = values.Select(x => x ?? double.NegativeInfinity).ToArray();
        // Direct noise probes check the draw order independently of the scene.
        var errors = Enumerable.Range(0, values.Length).Where(i => values[i].HasValue)
            .Take(4).Select(i => visible[i] - means[i]);
        return [.. Describe(visible, side), .. errors];
    }
}
