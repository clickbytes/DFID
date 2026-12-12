using System.Runtime.CompilerServices;

namespace DFID.Sim.Machine;

// The CPU and cache model traverse exactly the same stream. Generic struct
// specialization keeps the counter and model out of the measured kernel.
internal interface IProjectionBuffer
{
    int ReadSource(int index);
    int ReadImage(int pixel);
    void WriteImage(int pixel, int value);
}

internal readonly record struct CpuBuffer(int[] Source, int[] Image) : IProjectionBuffer
{
    public int ReadSource(int index) => Source[index];
    public int ReadImage(int pixel) => Image[pixel];
    public void WriteImage(int pixel, int value) => Image[pixel] = value;
}

internal readonly record struct ProjectionLayout(string Order, string Layout)
{
    internal static readonly ProjectionLayout[] All =
        (from layout in new[] { "soa", "aos" }
         from order in new[] { "column", "plane", "blocked" }
         select new ProjectionLayout(order, layout)).ToArray();

    public int Words => Layout == "soa" ? 1 : 4;
    private const int Block = 64;
    public int Groups(int n) => Order switch
    {
        "column" => n * n,
        "plane" => n,
        _ => (n * n + Block - 1) / Block
    };

    [MethodImpl(MethodImplOptions.NoInlining)]
    public void Project<T>(int n, T memory) where T : struct, IProjectionBuffer
    {
        int pixels = n * n, words = Words;
        if (Order == "column")
        {
            for (int p = 0; p < pixels; p++)
            {
                int sum = 0;
                for (int z = 0; z < n; z++)
                    sum += memory.ReadSource((z * pixels + p) * words);
                memory.WriteImage(p, sum);
            }
            return;
        }

        int width = Order == "plane" ? pixels : Block;
        for (int start = 0; start < pixels; start += width)
        {
            int stop = Math.Min(start + width, pixels);
            for (int p = start; p < stop; p++) memory.WriteImage(p, 0);
            for (int z = 0; z < n; z++)
                for (int p = start; p < stop; p++)
                {
                    int value = memory.ReadSource((z * pixels + p) * words);
                    memory.WriteImage(p, memory.ReadImage(p) + value);
                }
        }
    }
}
