using DFID.Sim.Application;
using DFID.Sim.Core;

namespace DFID.Sim.Simulation;

// A diagnostic execution separate from the timed kernel. Count scalar accesses
// and additions on one known source, checking the result against the normal path.
public static class SheetCounters
{
    public static Workload[] Record(int side, int seed)
    {
        var reference = new Observe(new SheetProjector()).Run(side, seed, "near", false);
        var estimate = BlindInference.Run(reference.Data);
        int pixels = side * side;
        var source = new int[side * pixels];
        var random = new Random(seed);
        for (int i = 0; i < pixels; i++) source[i] = random.Next(1, 10);
        var image = new int[pixels];
        var batches = new Workload[side + 1];

        for (int y = 0; y < side; y++)
        {
            long reads = 0, adds = 0, writes = 0;
            for (int x = 0; x < side; x++)
            {
                int column = y * side + x;
                int value = 0;
                for (int z = 0; z < side; z++)
                {
                    value += source[z * pixels + column];
                    reads++;
                    adds++;
                }
                image[column] = value;
                writes++;
            }
            batches[y] = new(1, sizeof(int) * reads, adds, sizeof(int) * writes);
            if (reference.Trace.Tiles != side || batches[y] != (reference.Trace with { Tiles = 1 }))
                throw new InvalidOperationException("Projection counts disagree with the pilot workload.");
        }

        int sum = 0;
        long inputs = 0;
        foreach (int value in image)
        {
            sum += value;
            inputs++;
        }
        batches[side] = new(1, sizeof(int) * inputs, inputs, sizeof(int));
        if (!image.SequenceEqual(reference.Data.Columns) || sum != estimate.ColumnSum ||
            estimate.Status != "UNKNOWN" || estimate.Depth is not null)
            throw new InvalidOperationException("Instrumented image or reconstruction disagrees with CPU reference.");
        return batches;
    }
}
