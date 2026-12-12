namespace DFID.Sim.Simulation;

public record EpochCase(int Seed, double ObservedPosition, double ObservedVelocity, double Acceleration)
{
    public double Truth(double years) => 0.4 + years * 0.0004 + 0.5 * years * years * Acceleration;
}

public static class EpochCases
{
    public const double PositionSd = 0.02, VelocitySd = 0.00005, AccelerationSd = 0.000001;
    public const int OriginYear = -1000;
    public static IEnumerable<EpochCase> Generate()
    {
        foreach (int seed in Enumerable.Range(110000, 8192))
        {
            double Draw(string role) => new VolumeStream("epoch-uncertainty-v1/" + role, seed).Normal();
            yield return new(seed, 0.4 + PositionSd * Draw("position"),
                0.0004 + VelocitySd * Draw("velocity"), AccelerationSd * Draw("acceleration"));
        }
    }
}
