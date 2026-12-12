using DFID.Sim.Core;
using DFID.Sim.Application;

namespace DFID.Sim.Machine;

public record Profile(string Name, long BytesPerNs, long LatencyNs, long OpsPerNs, long LaunchNs, int Lanes)
{
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Name) || BytesPerNs <= 0 || LatencyNs < 0 ||
            OpsPerNs <= 0 || LaunchNs < 0 || Lanes is < 1 or > 1024)
            throw new ArgumentException("Invalid machine profile.");
    }
}

// One FIFO clock per resource. Events are ordered by ready time and insertion sequence.
internal sealed class Resources(int lanes)
{
    private readonly PriorityQueue<int, (long Time, int Lane)> free =
        new(Enumerable.Range(0, lanes).Select(i => (i, (0L, i))));
    public long Reserve(long ready, long duration)
    {
        free.TryDequeue(out var lane, out var slot);
        long end = checked(Math.Max(ready, slot.Time) + duration);
        free.Enqueue(lane, (end, lane));
        return end;
    }
}

public sealed class Replay(Profile profile, bool serial) : IReplay
{
    private enum Stage { Read, Compute, Write }
    private static long Cost(long amount, long rate, long overhead) =>
        checked(overhead + 1 + (amount - 1) / rate);

    public Timing Run(Workload trace)
    {
        profile.Validate();
        trace.Validate();
        long read = Cost(trace.ReadBytes, profile.BytesPerNs, profile.LatencyNs);
        long compute = Cost(trace.Operations, profile.OpsPerNs, profile.LaunchNs);
        long write = Cost(trace.WriteBytes, profile.BytesPerNs, profile.LatencyNs);
        checked
        {
            long r = read * trace.Tiles, c = compute * trace.Tiles, w = write * trace.Tiles;
            if (serial) return new(r + c + w, r, c, w, 0);

            var link = new Resources(1);
            var cores = new Resources(profile.Lanes);
            var events = new PriorityQueue<Stage, (long Time, int Sequence)>();
            int sequence = 0;
            void At(long time, Stage stage) => events.Enqueue(stage, (time, sequence++));
            for (int i = 0; i < trace.Tiles; i++) At(0, Stage.Read);
            long elapsed = 0, queue = 0;
            while (events.TryDequeue(out var stage, out var key))
            {
                var resource = stage == Stage.Compute ? cores : link;
                long cost = stage switch { Stage.Read => read, Stage.Compute => compute, _ => write };
                long end = resource.Reserve(key.Time, cost);
                queue += end - key.Time - cost;
                if (stage == Stage.Write) elapsed = Math.Max(elapsed, end);
                else At(end, stage + 1);
            }
            return new(elapsed, r, c, w, queue);
        }
    }
}
