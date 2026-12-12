using DFID.Sim.Core;

namespace DFID.Sim.Machine;

public record FrameStream(string Schema, bool QualityPassed, long FrameIntervalNs, Workload[] Frames)
{
    public void Validate()
    {
        if (Schema != "dfid-s04-stream/1" || Frames is not { Length: >= 1 and <= 64 } ||
            FrameIntervalNs <= 0 || Frames.Any(f => f is null || f != Frames[0]))
            throw new ArgumentException("Expected a finite S04 stream with identical projection workloads.");
        var f = Frames[0];
        f.Validate();
        if (f.Tiles is < 4 or > 64 || f.Operations != f.Tiles * f.Tiles ||
            f.ReadBytes != 4 * f.Operations || f.WriteBytes != 4 * f.Tiles)
            throw new ArgumentException("Trace is inconsistent with S04 projection.");
    }
}

public record CapturePolicy(int Capacity, int Burst, long StorageBytesPerNs, long StorageLatencyNs,
    int? FailedFrame, long StallNs)
{
    public void Validate(int frames)
    {
        if (Capacity is < 1 or > 64 || Burst is < 1 or > 64 || StorageBytesPerNs < 1 ||
            StorageLatencyNs < 0 || StallNs < 0 || FailedFrame is < 0 || FailedFrame >= frames ||
            (FailedFrame.HasValue != (StallNs > 0)))
            throw new ArgumentException("Invalid bounded capture or stall policy.");
    }
}

public record Captured(int Frame, long ArrivalNs, long? ComputeStartNs, long? StoredNs)
{
    public long? LatencyNs => StoredNs - ArrivalNs;
}

public record CaptureResult(int Dropped, int PeakFrames, long StorageBytes, long ElapsedNs,
    long? P95LatencyNs, bool FaultInjected, Captured[] Timeline);

// A frame holds a slot until storage completes. A single compute engine and a
// separate FIFO writer can overlap. An injected stall affects the writer only.
public static class Acquisition
{
    public static CaptureResult Run(FrameStream stream, CapturePolicy policy, long serviceNs)
    {
        stream.Validate();
        policy.Validate(stream.Frames.Length);
        if (serviceNs < 1) throw new ArgumentException("Positive service time required.");
        var inFlight = new Queue<long>();
        var timeline = new List<Captured>();
        long computeFree = 0, writerFree = 0, stored = 0;
        int peak = 0;
        bool injected = false;
        checked
        {
            for (int id = 0; id < stream.Frames.Length; id++)
            {
                long arrival = id / policy.Burst * stream.FrameIntervalNs;
                while (inFlight.TryPeek(out long end) && end <= arrival) inFlight.Dequeue();
                if (inFlight.Count == policy.Capacity)
                {
                    timeline.Add(new(id, arrival, null, null));
                    continue;
                }

                long start = Math.Max(arrival, computeFree);
                computeFree = start + serviceNs;
                long bytes = stream.Frames[id].Tiles * stream.Frames[id].WriteBytes;
                stored += bytes;
                writerFree = Math.Max(computeFree, writerFree) + policy.StorageLatencyNs +
                    1 + (bytes - 1) / policy.StorageBytesPerNs;
                if (id == policy.FailedFrame)
                {
                    writerFree += policy.StallNs;
                    injected = true;
                }
                timeline.Add(new(id, arrival, start, writerFree));
                inFlight.Enqueue(writerFree);
                peak = Math.Max(peak, inFlight.Count);
            }
        }
        var latencies = timeline.Where(x => x.StoredNs.HasValue).Select(x => x.LatencyNs).Order().ToArray();
        return new(timeline.Count - latencies.Length, peak, stored, writerFree,
            latencies[(95 * latencies.Length - 1) / 100], injected, timeline.ToArray());
    }
}
