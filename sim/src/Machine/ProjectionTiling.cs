namespace DFID.Sim.Machine;

// A width represents a span of x within a single row. Every x is a complete depth reduction.
public sealed record TilePlan(int Side, int Slabs, int Width)
{
    internal void Validate()
    {
        if (Side is not (16 or 32 or 64 or 128 or 256) || Slabs is not (1 or 4) ||
            Width < 1 || Width > Side)
            throw new ArgumentException("Expected 1 or 4 slabs, side 16..256 in powers of two, width 1..side.");
    }

    private Tile Chunk(int id, int width) =>
        new(id, 8L * Side * width, (Side + Slabs) * width, 8L * Slabs * width, []);

    internal MachineTrace Build()
    {
        Validate();
        int perRow = (Side + Width - 1) / Width;
        var tiles = new Tile[Side * perRow];
        int i = 0;
        for (int y = 0; y < Side; y++)
            for (int x = 0; x < Side; x += Width)
            {
                tiles[i] = Chunk(i, Math.Min(Side - x, Width));
                i++;
            }
        return new MachineTrace(MachineTrace.Version, tiles);
    }

    // Geometry-only overload for the CPU benchmark. It never accepts device rates.
    internal static int MaxFit(int side, int slabs, long capacity, long block, long metadata)
    {
        if (side is < 1 or > 256 || slabs is not (1 or 4) || side % slabs != 0 ||
            capacity <= 0 || block <= 0 || metadata <= 0)
            throw new ArgumentException("Invalid capacity or slab geometry.");
        long slots = capacity / checked(block + metadata);
        return (int)Math.Min(side, slots * block / (8L * (side + slabs)));
    }

    internal static int MaxFit(int side, int slabs, PlacementProtocol spec)
    {
        var row = new TilePlan(side, slabs, side);
        row.Validate();
        spec.Validate();
        int width = MaxFit(side, slabs, spec.BankWorkingBytes, spec.BlockBytes, spec.MetadataPerBlock);
        var model = new PlacementModel(spec);
        bool Fits(int w) => model.Footprint(row.Chunk(0, w)) <= spec.BankWorkingBytes;
        if ((width > 0 && !Fits(width)) || (width < side && Fits(width + 1)))
            throw new InvalidOperationException("Width and placement model disagree on capacity.");
        return width;
    }
}

public sealed record TilingCost(string Policy, long ElapsedNs, long ControllerNs, long LinkNs,
    long MemoryNs, long ComputeNs, long CommitNs, long LinkBytes, long MetadataBytes,
    int LocalTiles, int FallbackTiles, int CpuPreferred);

public sealed record TilingCandidate(int Width, int Tiles, int Remainder, long ReadBytes, long Operations,
    long WriteBytes, long PeakWorkingBytes, bool Fits, TilingCost[] Runs)
{
    internal TilingCost Adaptive => Runs.Single(x => x.Policy == "adaptive");
}

public sealed record TilingOracle(int Width, long AdaptiveNs);

public sealed record TilingComparison(int Side, int Slabs, long BankWorkingBytes, int MaxFitWidth,
    int SelectedWidth, long SelectionNs, long RowAdaptiveNs, long AdaptiveNs, long ReductionNs,
    long LinkBytesSaved, TilingOracle? Oracle, TilingCandidate[] Candidates);

public static class ProjectionTiling
{
    public static TilingComparison Compare(int side, int slabs, PlacementProtocol spec)
    {
        int fit = TilePlan.MaxFit(side, slabs, spec);
        int selected = fit > 0 ? fit : side;
        int[] widths = fit == 0 ? [side] : [side, fit, Math.Max(1, fit/2), Math.Max(1, fit/4)];
        var candidates = widths.Distinct().Select(w => Replay(new(side, slabs, w), spec)).ToArray();
        var baseline = candidates.Single(c => c.Width == side).Adaptive;
        var chosen = candidates.Single(c => c.Width == selected).Adaptive;
        long Time(TilingCandidate c) => checked(c.Adaptive.ElapsedNs + spec.SelectionNs);
        var oracle = candidates.Where(c => c.Fits).OrderBy(Time).ThenByDescending(c => c.Width)
            .Select(c => new TilingOracle(c.Width, Time(c))).FirstOrDefault();
        long elapsed = checked(chosen.ElapsedNs + spec.SelectionNs);
        return new(side, slabs, spec.BankWorkingBytes, fit, selected, spec.SelectionNs,
            baseline.ElapsedNs, elapsed, baseline.ElapsedNs - elapsed,
            baseline.LinkBytes - chosen.LinkBytes, oracle, candidates);
    }

    private static TilingCandidate Replay(TilePlan plan, PlacementProtocol spec)
    {
        var trace = plan.Build();
        var result = new PlacementStudy(spec).Run(trace);
        long area = (long)plan.Side * plan.Side;
        long read = trace.Tiles.Sum(t => t.ReadBytes), write = trace.Tiles.Sum(t => t.WriteBytes);
        if (read != 8 * area * plan.Side || write != 8 * area * plan.Slabs ||
            result.Operations != area * (plan.Side + plan.Slabs) || result.RankingStatus != "WITHHELD")
            throw new InvalidOperationException("Projection work or evidence scope changed.");
        long peak = result.Runs[0].Decisions.Max(d => d.LocalWorkingBytes);
        bool fits = peak <= spec.BankWorkingBytes;
        var totals = result.Runs.Select(run =>
        {
            var decisions = run.Decisions;
            int rejected = run.Policy == "fixed-cpu" ? 0 :
                decisions.Count(d => d.LocalWorkingBytes > spec.BankWorkingBytes);
            if (decisions.Length != trace.Tiles.Length || run.Rejections != rejected)
                throw new InvalidOperationException("Incomplete placement accounting.");
            return new TilingCost(run.Policy, run.ElapsedNs, run.ControllerNs,
                decisions.Sum(d => d.Cost.LinkNs), decisions.Sum(d => d.Cost.MemoryNs),
                decisions.Sum(d => d.Cost.ComputeNs), decisions.Sum(d => d.Cost.CommitNs),
                run.LinkBytes, run.MetadataBytes, run.LocalTiles, run.Rejections,
                decisions.Count(d => d.LocalStatus == "cpu-preferred"));
        }).ToArray();
        return new(plan.Width, trace.Tiles.Length, plan.Side % plan.Width, read, result.Operations,
            write, peak, fits, totals);
    }
}
