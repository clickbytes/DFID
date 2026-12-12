using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace DFID.Sim.Simulation;

// SplitMix64 for deterministic synthetic draws. Each role starts from a separate SHA-256 key.
internal sealed class VolumeStream
{
    private ulong state;

    public VolumeStream(string purpose, int seed)
    {
        string key = FormattableString.Invariant($"dfid-volume/1/{purpose}/{seed}");
        state = BinaryPrimitives.ReadUInt64LittleEndian(SHA256.HashData(Encoding.UTF8.GetBytes(key)));
    }

    public double Unit()
    {
        unchecked
        {
            ulong z = state += 0x9E3779B97F4A7C15UL;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return ((z ^ (z >> 31)) >> 11) * (1.0 / (1UL << 53));
        }
    }

    public double Normal() => Math.Sqrt(-2 * Math.Log(1 - Unit())) * Math.Cos(Math.Tau * Unit());
}
