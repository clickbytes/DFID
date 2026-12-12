using DFID.Sim.Machine;
using System.Security.Cryptography;

namespace DFID.Sim.Cli;

internal static class TilingExperiment
{
    public static void Run(string path)
    {
        var raw = File.ReadAllBytes(path);
        var protocol = Files.Parse<PlacementProtocol>(raw);
        // Validate the supplied base as well as each variant before sweeping the budget.
        if (protocol.BankWorkingBytes <= 0) throw new ArgumentException("Invalid base bank budget.");
        var rows = from n in new[] {16, 32, 64, 128, 256}
                   from k in new[] {1, 4}
                   from bytes in new[] {128, 16384, 65536, 262144}
                   select ProjectionTiling.Compare(n, k, protocol with { BankWorkingBytes = bytes });
        Console.WriteLine(Files.Json(new
        {
            schema = "dfid-volume-tiling/1", scope = "logical float64 projections, uncalibrated virtual costs",
            rankingStatus = "WITHHELD", hardwareRanking = (string?)null, protocol,
            protocolSha256 = Convert.ToHexStringLower(SHA256.HashData(raw)), rows
        }));
    }
}
