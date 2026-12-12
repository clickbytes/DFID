using DFID.Sim.Machine;
using DFID.Sim.Core;

namespace DFID.Sim.Cli;

// Resource assumptions for the logical projection only. The numeric result is identical across profiles.
internal static class VolumeReplay
{
    public static readonly string[] Names = ["cpu-reference", "gpu-model", "local-model"];

    public static BoundedProfile Profile(string name) => name switch
    {
        "cpu-reference" => new(new(name, 32, 80, 4, 10, 4), 4, 2, Banks: 2),
        "gpu-model" => new(new(name, 128, 30, 64, 5000, 8), 6, 4, Banks: 2,
            LinkBytesPerNs: 16, LinkLatencyNs: 200),
        "local-model" => new(new(name, 64, 100, 2, 30, 8), 8, 4, Banks: 4),
        _ => throw new ArgumentException("Unknown machine. Use cpu-reference, gpu-model or local-model.")
    };

    public static Workload Projection(int n, int slabs) =>
        new(n, n * n * sizeof(double), n * n + n * slabs, n * slabs * sizeof(double));

    public static ProjectionTrace Run(int side, string name)
    {
        var profile = Profile(name);
        var simulator = new BoundedReplay(profile);
        ReplayReport Replay(int slabs) => simulator.Run(MachineTrace.From(Projection(side, slabs)));
        return new(side, profile, Replay(1), Replay(4));
    }
}

internal record ProjectionTrace(int Side, BoundedProfile Profile, ReplayReport Column, ReplayReport Slabs);
