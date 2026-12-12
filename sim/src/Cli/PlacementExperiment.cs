using System.Security.Cryptography;
using System.Text;
using DFID.Sim.Machine;

namespace DFID.Sim.Cli;

// Logical row projections. Only placement and resource assumptions may change within a row.
internal static class PlacementExperiment
{
    private sealed record Scenario(string Resource, PlacementProtocol Parameters);
    private sealed record Replay(string Resource, string TraceSha256, PlacementResult Result);

    public static void Run(string path)
    {
        var p = Files.Read<PlacementProtocol>(path);
        Scenario[] variants =
        [
            new("base", p),
            new("link", p with { LinkBytesPerNs = checked(p.LinkBytesPerNs * 2) }),
            new("memory", p with { BankBytesPerNs = checked(p.BankBytesPerNs * 2) }),
            new("compute", p with
            {
                CpuOpsPerNs = checked(p.CpuOpsPerNs * 2),
                LocalOpsPerNs = checked(p.LocalOpsPerNs * 2)
            })
        ];
        var rows = from side in new[] {16, 32, 64, 128}
                   from slabs in new[] {1, 4}
                   select Compare(side, slabs, variants);
        Console.WriteLine(Files.Json(new
        {
            schema = "dfid-volume-placement/1",
            scope = "logical float64 projection only, uncalibrated virtual resources",
            rankingStatus = "WITHHELD", hardwareRanking = (string?)null, variants, rows
        }));
    }

    private static object Compare(int side, int slabs, Scenario[] variants)
    {
        var workload = VolumeReplay.Projection(side, slabs);
        var trace = MachineTrace.From(workload);
        var trials = variants.Select(variant =>
        {
            var result = new PlacementStudy(variant.Parameters).Run(trace);
            string hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(Files.Json(trace))));
            return new Replay(variant.Resource, hash, result);
        }).ToArray();
        if (trials.Any(t => t.TraceSha256 != trials[0].TraceSha256 ||
            t.Result.Operations != workload.Operations * side || t.Result.RankingStatus != "WITHHELD"))
            throw new InvalidOperationException("Placement replay changed the workload or ranking status.");

        long footprint = trials[0].Result.Runs[0].Decisions[0].LocalWorkingBytes;
        var protocol = variants[0].Parameters;
        return new
        {
            side, slabs, workload, model = trials[0].Result.Model, operations = trials[0].Result.Operations,
            readBytes = side * workload.ReadBytes, writeBytes = side * workload.WriteBytes,
            localWorkingBytes = footprint, capacityMarginBytes = protocol.BankWorkingBytes - footprint,
            policies = trials[0].Result.Runs.Select(run => Sensitivity(trials, run))
        };
    }

    private static object Sensitivity(Replay[] trials, PlacementRun baseline)
    {
        var reports = trials.Select(t =>
        {
            var run = t.Result.Runs.Single(r => r.Policy == baseline.Policy);
            var cpu = t.Result.Runs.Single(r => r.Policy == "fixed-cpu");
            var decisions = run.Decisions;
            long link = decisions.Sum(r => r.Cost.LinkNs);
            // Each tile reserves its bank for its entire service. CPU tiles additionally serialize.
            long bank = decisions.GroupBy(r => r.Bank).Max(g => g.Sum(r => r.Cost.ServiceNs));
            long host = decisions.Where(r => r.Target == "cpu").Sum(r => r.Cost.ServiceNs);
            long floor = Math.Max(Math.Max(link, run.ControllerNs), Math.Max(bank, host));
            if (floor > run.ElapsedNs) throw new InvalidOperationException("Overlapping exclusive resource service.");
            return new
            {
                t.Resource, t.TraceSha256, run.ElapsedNs, reductionNs = baseline.ElapsedNs - run.ElapsedNs,
                run.LinkBytes, linkBytesSavedVsCpu = cpu.LinkBytes - run.LinkBytes,
                run.MetadataBytes, run.LocalTiles, fallbackTiles = run.Rejections,
                cpuPreferred = decisions.Count(r => r.LocalStatus == "cpu-preferred"),
                linkNs = link, memoryNs = decisions.Sum(r => r.Cost.MemoryNs),
                computeNs = decisions.Sum(r => r.Cost.ComputeNs), commitNs = decisions.Sum(r => r.Cost.CommitNs),
                run.ControllerNs, busiestBankNs = bank, cpuBusyNs = host,
                elapsedLowerBoundNs = floor, tilesPerNsUpperBound = (double)decisions.Length / floor
            };
        }).ToArray();

        long largest = reports.Max(r => r.reductionNs);
        string[] winners = reports.Where(r => largest > 0 && r.reductionNs == largest)
            .Select(r => r.Resource).ToArray();
        string bottleneck = winners.Length switch { 0 => "no-positive-reduction", 1 => winners[0], _ => "tie" };
        return new { baseline.Policy, modeledBottleneck = bottleneck, positiveMaxima = winners, reports };
    }
}
