using DFID.Sim.Application;
using DFID.Sim.Core;

namespace DFID.Sim.Simulation;

// A static optically thin scene with one populated plane. Integer units are arbitrary.
public sealed class SheetProjector : IProjector
{
    public (Observation Data, Workload Trace) Project(int side, int seed, string sheet, bool marker)
    {
        int pixels = side * side;
        var volume = new int[pixels * side];
        var random = new Random(seed);
        int offset = sheet == "near" ? 0 : volume.Length - pixels;
        for (int i = 0; i < pixels; i++) volume[offset + i] = random.Next(1, 10);

        var image = new int[pixels];
        for (int i = 0; i < pixels; i++)
        {
            int sum = 0;
            for (int z = 0; z < side; z++) sum += volume[z * pixels + i];
            image[i] = sum;
        }
        // Separate idealized foreground probe, outside the projection workload.
        int? probe = marker ? volume.Take(pixels).Sum() : null;
        return (new(side, image, probe), new(side, side * side * sizeof(int), side * side, side * sizeof(int)));
    }
}
