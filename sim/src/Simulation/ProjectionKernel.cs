namespace DFID.Sim.Simulation;

public static class ProjectionKernel
{
    // One sequential accumulation per sightline. Timers exclude allocation and generation.
    public static void Project(int side, int[] volume, int[] image)
    {
        int pixels = side * side;
        for (int i = 0; i < pixels; i++)
        {
            int sum = 0;
            for (int z = 0; z < side; z++) sum += volume[z * pixels + i];
            image[i] = sum;
        }
    }
}
