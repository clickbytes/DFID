namespace DFID.Sim.Machine;

// All callbacks run on one virtual clock. Ties use insertion order.
internal sealed class VirtualClock
{
    private readonly PriorityQueue<Action, (long Time, long Sequence)> events = new();
    private long sequence;
    public long Now { get; private set; }

    public void Schedule(long time, Action action)
    {
        if (time < Now) throw new InvalidOperationException("Event in the past.");
        events.Enqueue(action, (time, sequence++));
    }

    public void Drain()
    {
        while (events.TryDequeue(out var callback, out var key))
        {
            Now = key.Time;
            callback();
        }
    }
}

// FIFO half-duplex server. Reserving in arrival order avoids a second event queue.
internal sealed class TransferServer(VirtualClock clock, long rate, long latency)
{
    private long available;
    public long BusyNs { get; private set; }

    public void Transfer(long bytes, Action onComplete)
    {
        checked
        {
            long cost = latency + 1 + (bytes - 1) / rate;
            BusyNs += cost;
            available = Math.Max(available, clock.Now) + cost;
        }
        clock.Schedule(available, onComplete);
    }
}

// Credits cover the data in transit as well as work waiting for the consumer.
internal sealed class BufferCredits(int capacity)
{
    private int used, peak;
    private long slotNs, blockedNs;
    public bool Full => used == capacity;

    public void Reserve(long blocked)
    {
        if (Full) throw new InvalidOperationException("Capacity exceeded.");
        peak = Math.Max(peak, ++used);
        blockedNs = checked(blockedNs + blocked);
    }

    public void Release(long duration)
    {
        if (--used < 0) throw new InvalidOperationException("Unbalanced buffer release.");
        slotNs = checked(slotNs + duration);
    }

    public Occupancy Snapshot() => used == 0 ? new(peak, slotNs, blockedNs)
        : throw new InvalidOperationException("Unreleased buffer.");
}
