using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace AdaptivePilot;

sealed class Draws(string name)
{
    readonly byte[] key = SHA256.HashData(Encoding.UTF8.GetBytes(name));

    // The complete namespace identifies a fixed number of blocks per session.
    public void Fill(long session, Span<double> values)
    {
        if (session < 0 || values.Length % 4 != 0) throw new ArgumentOutOfRangeException();
        Span<byte> input = stackalloc byte[40], output = stackalloc byte[32];
        key.AsSpan().CopyTo(input);
        ulong first = checked((ulong)session * (ulong)(values.Length / 4));
        for (int i = 0; i < values.Length; i += 4)
        {
            BinaryPrimitives.WriteUInt64LittleEndian(input[32..], first + (ulong)(i / 4));
            SHA256.HashData(input, output);
            for (int word = 0; word < 4; word++)
            {
                ulong x = BinaryPrimitives.ReadUInt64LittleEndian(output[(word * 8)..]);
                values[i + word] = (x >> 11) * (1.0 / (1UL << 53));
            }
        }
    }
}

// This finite lookup is specific to the pilot rates. Rescale at the mode to
// avoid underflow in exp(-lambda) for the longer exposures.
sealed class Poisson
{
    readonly int start;
    readonly double[] cdf;

    public Poisson(double mean)
    {
        if (!(mean >= 50 && mean <= 100_000)) throw new ArgumentOutOfRangeException(nameof(mean));
        int radius = (int)Math.Ceiling(16 * Math.Sqrt(mean) + 32);
        int mode = (int)mean;
        start = Math.Max(0, mode - radius);
        cdf = new double[mode + radius - start + 1];
        cdf[mode - start] = 1;
        for (int i = mode - start; i > 0; --i) cdf[i - 1] = cdf[i] * (start + i) / mean;
        for (int i = mode - start + 1; i < cdf.Length; ++i) cdf[i] = cdf[i - 1] * mean / (start + i);
        double total = 0, correction = 0;
        for (int i = 0; i < cdf.Length; i++)
        {
            double next = cdf[i] - correction;
            double sum = total + next;
            correction = (sum - total) - next;
            total = sum;
            cdf[i] = sum;
        }
        for (int i = 0; i < cdf.Length; i++) cdf[i] /= total;
    }

    public int Sample(double u)
    {
        if (!(u >= 0 && u < 1)) throw new ArgumentOutOfRangeException(nameof(u));
        int lo = 0, hi = cdf.Length - 1;
        while (lo < hi)
        {
            int mid = (lo + hi) / 2;
            if (u < cdf[mid]) hi = mid;
            else lo = mid + 1;
        }
        return start + lo;
    }
}
