namespace DFID.Sim.Machine;

// Each call owns its virtual resources. No timing state leaks across experiments.
public sealed class BoundedReplay(BoundedProfile profile)
{
    public ReplayReport Run(MachineTrace trace)
    {
        profile.Validate();
        trace.Validate();
        return new Schedule(profile).Run(trace.Tiles);
    }

    private sealed class Job(Tile tile)
    {
        public readonly Tile Task = tile;
        public readonly List<Job> Successors = [];
        public int Remaining = tile.DependsOn.Length;
        public long Ready, Start, ReadEnd, ComputeStart, ComputeEnd, WriteEnd, End;
        public int Lane, Bank;
        public TileTiming Timing() => new(Task.Id, Ready, Start, ComputeStart, ComputeEnd, WriteEnd, End, Lane, Bank);
    }

    private sealed class Schedule
    {
        private readonly BoundedProfile profile;
        private readonly VirtualClock clock = new();
        private readonly BufferCredits input, output;
        private readonly TransferServer[] banks;
        private readonly TransferServer? link;
        private readonly Queue<Job> waiting = new(), loaded = new();
        private readonly SortedSet<int> idle;
        private readonly long[] laneBusy;
        private int reads, writes, completed;
        private long bankRead, bankWrite, uploaded, downloaded, operations, launch;

        public Schedule(BoundedProfile profile)
        {
            this.profile = profile;
            input = new(profile.ReadCapacity);
            output = new(profile.WriteCapacity);
            var device = profile.Device;
            banks = Enumerable.Range(0, profile.Banks)
                .Select(_ => new TransferServer(clock, device.BytesPerNs, device.LatencyNs)).ToArray();
            if (profile.LinkBytesPerNs > 0) link = new(clock, profile.LinkBytesPerNs, profile.LinkLatencyNs);
            idle = new(Enumerable.Range(0, device.Lanes));
            laneBusy = new long[device.Lanes];
        }

        public ReplayReport Run(Tile[] tiles)
        {
            var jobs = tiles.Select(t => new Job(t)).ToArray();
            var index = jobs.ToDictionary(j => j.Task.Id);
            foreach (var job in jobs)
            {
                foreach (int parent in job.Task.DependsOn) index[parent].Successors.Add(job);
                if (job.Remaining == 0) Release(job);
            }
            clock.Drain();
            if (completed != jobs.Length)
                throw new ArgumentException("Dependency cycle or stalled schedule.");
            var traffic = Reconcile(tiles);
            return new("bounded-uncalibrated-v2", clock.Now, reads, writes, completed,
                input.Snapshot(), output.Snapshot(), banks.Select(b => b.BusyNs).ToArray(), laneBusy,
                link?.BusyNs ?? 0, launch, traffic, jobs.Select(j => j.Timing()).ToArray());
        }

        private void Release(Job job)
        {
            job.Ready = Math.Max(job.Task.ReleaseNs, clock.Now);
            clock.Schedule(job.Ready, () => { waiting.Enqueue(job); Admit(); });
        }

        private void Admit()
        {
            while (!input.Full && waiting.TryDequeue(out var job))
            {
                job.Start = clock.Now;
                job.Bank = job.Task.Id % banks.Length;
                input.Reserve(job.Start - job.Ready);
                if (link is not null && !profile.Resident)
                {
                    uploaded = checked(uploaded + job.Task.ReadBytes);
                    link.Transfer(job.Task.ReadBytes, () => Read(job));
                }
                else Read(job);
            }
        }

        private void Read(Job job)
        {
            long bytes = job.Task.ReadBytes - job.Task.CachedReadBytes;
            bankRead = checked(bankRead + bytes);
            void Loaded()
            {
                reads++;
                job.ReadEnd = clock.Now;
                loaded.Enqueue(job);
                Dispatch();
            }
            if (bytes == 0) clock.Schedule(clock.Now, Loaded);
            else banks[job.Bank].Transfer(bytes, Loaded);
        }

        // Reserve write space before launch. A completed kernel never overwrites a full buffer.
        private void Dispatch()
        {
            while (!output.Full && idle.Count != 0 && loaded.TryDequeue(out var job))
            {
                job.Lane = idle.Min;
                idle.Remove(job.Lane);
                job.ComputeStart = clock.Now;
                output.Reserve(clock.Now - job.ReadEnd);
                input.Release(clock.Now - job.Start);
                var device = profile.Device;
                checked
                {
                    long duration = device.LaunchNs + 1 + (job.Task.Operations - 1) / device.OpsPerNs;
                    operations += job.Task.Operations;
                    launch += device.LaunchNs;
                    laneBusy[job.Lane] += duration;
                    clock.Schedule(clock.Now + duration, () => Write(job));
                }
                Admit();
            }
        }

        private void Write(Job job)
        {
            job.ComputeEnd = clock.Now;
            idle.Add(job.Lane);
            bankWrite = checked(bankWrite + job.Task.WriteBytes);
            banks[job.Bank].Transfer(job.Task.WriteBytes, () =>
            {
                writes++;
                job.WriteEnd = clock.Now;
                if (link is null) Complete(job);
                else
                {
                    downloaded = checked(downloaded + job.Task.WriteBytes);
                    link.Transfer(job.Task.WriteBytes, () => Complete(job));
                }
            });
            Dispatch();
        }

        private void Complete(Job job)
        {
            completed++;
            job.End = clock.Now;
            output.Release(job.End - job.ComputeStart);
            foreach (var successor in job.Successors)
                if (--successor.Remaining == 0) Release(successor);
            Dispatch();
        }

        private Traffic Reconcile(Tile[] tiles)
        {
            long read = tiles.Sum(t => t.ReadBytes), write = tiles.Sum(t => t.WriteBytes);
            long cached = tiles.Sum(t => t.CachedReadBytes);
            if (reads != tiles.Length || writes != tiles.Length || bankRead != read - cached ||
                bankWrite != write || operations != tiles.Sum(t => t.Operations) ||
                uploaded != (link is null || profile.Resident ? 0 : read) ||
                downloaded != (link is null ? 0 : write))
                throw new InvalidOperationException("Inconsistent trace accounting.");
            return new(read, write, operations, cached, bankRead, bankWrite, uploaded, downloaded);
        }
    }
}
