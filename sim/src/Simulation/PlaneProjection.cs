using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace DFID.Sim.Simulation;

public sealed record PlaneProjection(double[] Columns, double[] Slabs, string DensitySha256)
{
    public delegate void Visitor(int z, ReadOnlySpan<double> plane);

    public static string Visit(int side, VolumePlanes source, Visitor visitor)
    {
        VolumePlanes.CheckSide(side);
        if (!BitConverter.IsLittleEndian) throw new PlatformNotSupportedException("Little-endian density digest required.");
        using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = new double[side * side];
        for (int z = 0; z < side; z++)
        {
            source.Fill(z, buffer);
            sha.AppendData(MemoryMarshal.AsBytes(buffer.AsSpan()));
            visitor(z, buffer);
        }
        return Convert.ToHexStringLower(sha.GetHashAndReset());
    }

    public static PlaneProjection Project(int side, VolumePlanes source)
    {
        VolumePlanes.CheckSide(side);
        int pixels = side * side;
        var columns = new double[pixels];
        var slabs = new double[4*pixels];
        string hash = Visit(side, source, (z, plane) =>
        {
            int offset = z / (side/4) * pixels;
            for (int i = 0; i < pixels; i++)
            {
                double d = plane[i];
                if (d is not (>= 0 and <= 1)) throw new ArgumentException("Invalid density.");
                columns[i] += d;
                slabs[offset + i] += d;
            }
        });
        for (int i = 0; i < pixels; i++) columns[i] /= side;
        for (int i = 0; i < slabs.Length; i++) slabs[i] /= side/4;
        return new(columns, slabs, hash);
    }
}
