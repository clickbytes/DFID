using System.Security.Cryptography;
using DFID.Sim.Application;

namespace DFID.Sim.Cli;

internal static class ArchiveCommands
{
    private static (T Value, string Digest) Read<T>(string path, string? expected = null)
    {
        byte[] bytes = File.ReadAllBytes(path);
        string digest = Convert.ToHexStringLower(SHA256.HashData(bytes));
        if (expected is not null && digest != expected)
            throw new ArgumentException("The residual input digest differs from the approved version.");
        var input = Files.Parse<T>(bytes);
        return (input, digest);
    }

    public static void Run(string[] args)
    {
        if (args is not ["archive", "audit", _, _] and not ["archive", "replay", _, _, _])
            throw new ArgumentException("dfid archive audit MANIFEST APPROVALS | archive replay MANIFEST APPROVALS PAIRS");
        var (manifest, digest) = Read<ArchiveManifest>(args[2]);
        var (catalog, catalogDigest) = Read<ApprovalCatalog>(args[3]);
        var audit = ArchiveAudit.Inspect(manifest, digest, catalog, catalogDigest);
        if (args[1] == "audit" || audit.Decision != "ELIGIBLE")
        {
            Console.WriteLine(Files.Json(audit));
            return;
        }

        var (inputs, pairsDigest) = Read<PairedInputs>(args[4], manifest.PairsSha256);
        Console.WriteLine(Files.Json(new { audit, pairs_sha256 = pairsDigest,
            scores = ArchiveResiduals.Score(manifest, inputs) }));
    }
}
