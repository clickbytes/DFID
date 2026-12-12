using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace DFID.Sim.Machine;

// No generator, virtual resource or estimator participates in this execution.
internal sealed partial class HostTilingKernel
{
    private readonly double[] source, output, reference;
    private readonly int side, slabs;

    public static double[] Dense(int side, int seed)
    {
        var rng = new Random(seed);
        var data = new double[side * side * side];
        for (int i = 0; i < data.Length; i++) data[i] = 1 - rng.NextDouble();
        return data;
    }

    public HostTilingKernel(int n, int k, double[] data)
    {
        side = n;
        slabs = k;
        source = data;
        output = new double[n * n * k];
        reference = new double[output.Length];

        // Independent, column-major scalar oracle in ascending depth order.
        int area = n * n, thickness = n / k;
        for (int p = 0; p < area; p++)
        for (int s = 0; s < k; s++)
        {
            double sum = 0;
            for (int z = s * thickness; z < (s + 1) * thickness; z++)
                sum += source[z * area + p];
            reference[s * area + p] = sum / thickness;
        }
    }

    public void Poison() => Array.Fill(output, double.NaN);

    public void Validate()
    {
        if (!MemoryMarshal.AsBytes(output.AsSpan()).SequenceEqual(MemoryMarshal.AsBytes(reference.AsSpan())))
            throw new InvalidOperationException("Host projection failed exact scalar parity.");
    }

    public string OutputSha256() => Convert.ToHexStringLower(SHA256.HashData(MemoryMarshal.AsBytes(output.AsSpan())));

    [MethodImpl(MethodImplOptions.NoInlining)]
    public void Execute(int width)
    {
        int n = side, area = n*n, thickness = n/slabs;
        for (int y = 0; y < n; y++)
        for (int start = 0; start < n; start += width)
        {
            int length = Math.Min(width, n - start);
            int first = y*n + start;
            for (int s = 0; s < slabs; s++)
            {
                int target = s*area + first;
                Array.Clear(output, target, length);
                for (int z = s*thickness; z < (s+1)*thickness; z++)
                {
                    int offset = z*area + first;
                    for (int x = 0; x < length; x++) output[target+x] += source[offset+x];
                }
                for (int x = 0; x < length; x++) output[target+x] /= thickness;
            }
        }
    }
}
