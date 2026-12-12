namespace DFID.Sim.Application;

public record NoiseScore(string Scene, int Seed, int Side, int Slabs, double ReferenceSd,
    double Exposure, double ReadingSd, double Rmse);

public static class NoiseStudy
{
    public const double FieldBudget = 1024, Setup = 0.05, ReadFraction = 0.25;
    public static IEnumerable<int> Seeds => Enumerable.Range(82000, 32);
    public static IReadOnlyList<double> NoiseLevels { get; } = Array.AsReadOnly(new[] {0, 0.005, 0.02, 0.05});

    public static (double Exposure, double ReadingSd) Allocation(int side, int slabs, double referenceSd, double fieldBudget = FieldBudget)
    {
        double ray = fieldBudget / (side * side);
        var allocation = new ObservationBudget(referenceSd == 0 ? 1 : referenceSd, Setup, ReadFraction)
            .Allocate(slabs, ray);
        return (allocation.ExposurePerReading, referenceSd == 0 ? 0 : allocation.NoiseSd);
    }
}
