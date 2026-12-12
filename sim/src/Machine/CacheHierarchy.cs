namespace DFID.Sim.Machine;

// Each set stores most recently used lines first. A negative signed tag denotes
// a dirty line. Zero is the unused sentinel. Valid line IDs start at one.
internal sealed class CacheHierarchy(CacheProfile profile)
{
    private sealed class Level(CacheLevel p)
    {
        private readonly int[] tags = new int[p.Sets * p.Ways];
        public long Misses, Writebacks, Visits;

        public bool Lookup(int line, bool write, out int dirtyVictim)
        {
            Visits++;
            dirtyVictim = -1;
            int start = line % p.Sets * p.Ways;
            int slot = start, stop = start + p.Ways;
            int id = line + 1;
            while (slot < stop && Math.Abs(tags[slot]) != id && tags[slot] != 0) slot++;
            bool hit = slot < stop && tags[slot] != 0;
            if (hit) write |= tags[slot] < 0;
            else if (slot == stop)
            {
                slot--;
                if (tags[slot] < 0)
                {
                    dirtyVictim = -tags[slot] - 1;
                    Writebacks++;
                }
            }
            for (int i = slot; i > start; i--) tags[i] = tags[i - 1];
            tags[start] = write ? -id : id;
            return hit;
        }
    }

    private readonly Level[] levels = [new(profile.L1), new(profile.L2), new(profile.L3)];
    private readonly int[] rows = Enumerable.Repeat(-1, profile.Banks * profile.NumaNodes).ToArray();
    private long transfers, conflicts, remote;

    public void Touch(int line, bool write) => Visit(0, line, write, false);

    private void Visit(int depth, int line, bool write, bool writeback)
    {
        if (depth == levels.Length)
        {
            Ram(line);
            return;
        }
        var level = levels[depth];
        if (level.Lookup(line, write, out int dirty)) return;
        if (dirty >= 0) Visit(depth + 1, dirty, true, true);
        // Full-line writebacks allocate without fetching stale data from below.
        if (writeback) return;
        level.Misses++;
        Visit(depth + 1, line, false, false);
    }

    private void Ram(int line)
    {
        transfers++;
        int node = (line * profile.LineBytes / 4096) % profile.NumaNodes;
        if (node != 0) remote++;
        int bank = node * profile.Banks + line % profile.Banks;
        int row = line / profile.Banks / (profile.BankRowBytes / profile.LineBytes);
        if (rows[bank] >= 0 && rows[bank] != row) conflicts++;
        rows[bank] = row;
    }

    internal void ResetCounters()
    {
        foreach (var level in levels) level.Visits = level.Misses = level.Writebacks = 0;
        transfers = conflicts = remote = 0;
    }

    internal MemoryRow Report(ProjectionLayout plan, int side)
    {
        var a = levels[0];
        var b = levels[1];
        var c = levels[2];
        if (transfers != c.Misses + c.Writebacks)
            throw new InvalidOperationException("Unreconciled memory traffic.");
        long sync = (long)(plan.Groups(side) - 1) * profile.SyncNs;
        long cost = a.Visits * profile.L1.Ns + b.Visits * profile.L2.Ns + c.Visits * profile.L3.Ns +
            transfers * profile.RamNs + conflicts * profile.ConflictNs + remote * profile.RemoteNs + sync;
        return new(side, plan.Order, plan.Layout, a.Visits, a.Misses, b.Misses, c.Misses,
            a.Writebacks, b.Writebacks, c.Writebacks, transfers * profile.LineBytes, conflicts,
            remote * profile.LineBytes, sync, cost);
    }
}
