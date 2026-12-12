using System.Runtime.CompilerServices;

namespace DFID.Sim.Machine;

internal sealed partial class HostTilingKernel
{
    [MethodImpl(MethodImplOptions.NoInlining)]
    public void ExecuteBands(int rows)
    {
        int n = side, area = n*n, thickness = n/slabs;
        for (int s = 0; s < slabs; s++)
        for (int first = 0; first < n; first += rows)
        {
            int end = Math.Min(n, first + rows);
            int start = s*area + first*n;
            int length = (end - first)*n;
            Array.Clear(output, start, length);
            for (int z = s*thickness; z < (s+1)*thickness; z++)
            for (int y = first; y < end; y++)
            {
                int offset = z*area + y*n, target = s*area + y*n;
                for (int x = 0; x < n; x++) output[target+x] += source[offset+x];
            }
            for (int p = start; p < start + length; p++) output[p] /= thickness;
        }
    }
}
