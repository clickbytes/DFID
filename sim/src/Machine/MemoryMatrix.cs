using System.Collections.Concurrent;

namespace DFID.Sim.Machine;

public sealed record CacheLevel(int Sets, int Ways, int Ns)
{
    internal bool Valid => Sets is >= 1 and <= 32768 && Ways is >= 1 and <= 16 && Ns is >= 1 and <= 10000;
}

public sealed record CacheProfile(string Schema, int LineBytes, CacheLevel L1, CacheLevel L2, CacheLevel L3,
    int Banks, int BankRowBytes, int RamNs, int ConflictNs, int NumaNodes, int RemoteNs, int SyncNs, bool Warm = false)
{
    public static CacheProfile Default { get; } = new("dfid-cache/1", 64,
        new(64, 8, 1), new(1024, 8, 4), new(8192, 16, 12), 8, 8192, 75, 30, 1, 0, 0);

    internal void Validate()
    {
        if (Schema != "dfid-cache/1" || LineBytes is not (4 or 8 or 16 or 32 or 64 or 128 or 256) ||
            L1 is not { Valid: true } || L2 is not { Valid: true } || L3 is not { Valid: true } ||
            Banks is < 1 or > 64 || BankRowBytes is < 4 or > 65536 || BankRowBytes % LineBytes != 0 ||
            RamNs is < 1 or > 10000 || ConflictNs is < 0 or > 10000 || NumaNodes is < 1 or > 8 ||
            RemoteNs is < 0 or > 10000 || SyncNs is < 0 or > 1000000)
            throw new ArgumentException("Invalid bounded cache or locality assumptions.");
    }
}

public sealed record MemoryRow(int Side, string Order, string Layout, long Accesses,
    long L1Misses, long L2Misses, long L3Misses, long L1Writebacks, long L2Writebacks, long L3Writebacks,
    long RamBytes, long BankConflicts, long RemoteBytes, long SyncNs, long ModeledNs);

public static class MemoryMatrix
{
    // The key space is bounded to 127 sides. Cache only immutable summaries for the default profile.
    private static readonly ConcurrentDictionary<int, Lazy<IReadOnlyList<MemoryRow>>> Rows = new();

    public static IReadOnlyList<MemoryRow> Summarize(int side)
    {
        ValidateSide(side);
        return Rows.GetOrAdd(side, n => new Lazy<IReadOnlyList<MemoryRow>>(() =>
            Array.AsReadOnly(ProjectionLayout.All.Select(l => Inspect(n, l.Order, l.Layout, CacheProfile.Default))
                .ToArray()))).Value;
    }

    public static MemoryRow Inspect(int side, string order, string layout, CacheProfile profile)
    {
        ValidateSide(side);
        profile.Validate();
        var plan = new ProjectionLayout(order, layout);
        if (!ProjectionLayout.All.Contains(plan))
            throw new ArgumentException("Expected column|plane|blocked and soa|aos.");
        var memory = new CacheHierarchy(profile);
        int wordsPerLine = profile.LineBytes / sizeof(int);
        int sourceWords = side * side * side * plan.Words;
        int output = (sourceWords + wordsPerLine - 1) / wordsPerLine;
        var buffer = new TraceBuffer(memory, output, wordsPerLine);
        if (profile.Warm)
        {
            plan.Project(side, buffer);
            memory.ResetCounters();
        }
        plan.Project(side, buffer);
        return memory.Report(plan, side);
    }

    internal static void ValidateSide(int side)
    {
        if (side is < 2 or > 128) throw new ArgumentException("Expected side 2..128.");
    }

    private readonly record struct TraceBuffer(CacheHierarchy Model, int OutputLine, int Words) : IProjectionBuffer
    {
        public int ReadSource(int index) { Model.Touch(index / Words, false); return 0; }
        public int ReadImage(int pixel) { Model.Touch(OutputLine + pixel / Words, false); return 0; }
        public void WriteImage(int pixel, int value) => Model.Touch(OutputLine + pixel / Words, true);
    }
}
