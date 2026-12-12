using DFID.Sim.Core;

namespace DFID.Sim.Machine;

public sealed record Tile(int Id, long ReadBytes, long Operations, long WriteBytes, int[] DependsOn,
    long ReleaseNs = 0, long CachedReadBytes = 0);

public sealed record MachineTrace(string Schema, Tile[] Tiles)
{
    public const string Version = "dfid-trace/2";

    public static MachineTrace From(Workload workload)
    {
        workload.Validate();
        return new(Version, Enumerable.Range(0, workload.Tiles).Select(id =>
            new Tile(id, workload.ReadBytes, workload.Operations, workload.WriteBytes, [])).ToArray());
    }

    internal void Validate()
    {
        if (Schema != Version || Tiles is not { Length: >= 1 and <= 100000 })
            throw new ArgumentException("Expected dfid-trace/2 with 1..100000 tiles.");

        var ids = new HashSet<int>();
        long edges = 0;
        foreach (var t in Tiles)
        {
            if (t is null || t.Id < 0 || !ids.Add(t.Id) || t.DependsOn is null ||
                t.ReleaseNs < 0 || t.ReadBytes <= 0 || t.WriteBytes <= 0 || t.Operations <= 0 ||
                t.CachedReadBytes < 0 || t.CachedReadBytes > t.ReadBytes)
                throw new ArgumentException("Invalid tile, release time, cache assumption or duplicate ID.");
            edges += t.DependsOn.Length;
            if (edges > 1000000) throw new ArgumentException("Too many dependencies.");
        }
        foreach (var t in Tiles)
        {
            var unique = new HashSet<int>();
            foreach (int d in t.DependsOn)
                if (d == t.Id || !ids.Contains(d) || !unique.Add(d))
                    throw new ArgumentException("Unknown, self or duplicate dependency.");
        }
    }
}

public sealed record BoundedProfile(Profile Device, int ReadCapacity, int WriteCapacity, int Banks = 1,
    long LinkBytesPerNs = 0, long LinkLatencyNs = 0, bool Resident = false)
{
    internal void Validate()
    {
        if (Device is null || ReadCapacity is < 1 or > 100000 || WriteCapacity is < 1 or > 100000 ||
            Banks is < 1 or > 1024 || LinkBytesPerNs < 0 || LinkLatencyNs < 0 ||
            LinkBytesPerNs == 0 && (Resident || LinkLatencyNs != 0))
            throw new ArgumentException("Invalid queue, bank or transfer profile.");
        Device.Validate();
    }
}

public sealed record TileTiming(int Id, long ReadyNs, long StartNs, long ComputeStartNs, long ComputeEndNs,
    long WriteEndNs, long EndNs, int Lane, int Bank);

public sealed record Traffic(long ReadBytes, long WriteBytes, long Operations, long CachedReadBytes,
    long BankReadBytes, long BankWriteBytes, long UploadBytes, long DownloadBytes);

public sealed record Occupancy(int Peak, long SlotNs, long BlockedNs);

public sealed record ReplayReport(string Model, long ElapsedNs, int Reads, int Writes, int Completions,
    Occupancy ReadBuffer, Occupancy WriteBuffer, long[] BankBusyNs, long[] LaneBusyNs,
    long LinkBusyNs, long LaunchNs, Traffic Traffic, TileTiming[] Tiles);
