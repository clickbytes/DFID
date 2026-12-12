using System.Reflection;
using System.Security.Cryptography;

namespace DFID.Sim.Cli;

internal static class VolumeProvenance
{
    internal static object Capture()
    {
        var entry = typeof(VolumeProvenance).Assembly;
        return new
        {
            build = entry.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion,
            runtime = Environment.Version.ToString(),
            platform = System.Runtime.InteropServices.RuntimeInformation.RuntimeIdentifier,
            binarySha256 = Directory.EnumerateFiles(AppContext.BaseDirectory, "*.dll").Order()
                .ToDictionary(p => Path.GetFileName(p), p => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(p)))),
            measurement = "synthetic equal-thickness averages", frame = "flat parallel rays",
            unit = "dimensionless", synthetic = true, hardwareRanking = (string?)null
        };
    }
}
