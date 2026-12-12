namespace DFID.Sim.Simulation;

public record PatchMeans(int Seed, int Overlap, double First, double Second);

public static class OverlapCases
{
    public const int Readings = 64;
    public const double CalibrationSd = 0.08, ReadSd = 0.04, Truth = 0.125;

    public static IEnumerable<PatchMeans> Generate()
    {
        foreach (int seed in Enumerable.Range(90000, 8192))
        {
            double Draw(string role) => new VolumeStream("overlap-v1/" + role, seed).Normal();
            double shared = Draw("shared"), first = Draw("first-calibration"), second = Draw("second-calibration");
            double readFirst = Draw("first-read"), readSecond = Draw("second-read");
            foreach (int overlap in new[] {0, 16, 32, 48, 64})
            {
                double common = CalibrationSd * Math.Sqrt(overlap) / Readings * shared;
                double personal = CalibrationSd * Math.Sqrt(Readings - overlap) / Readings;
                double read = ReadSd / Math.Sqrt(Readings);
                yield return new(seed, overlap, 0.375 + common + personal * first + read * readFirst,
                    0.5 + common + personal * second + read * readSecond);
            }
        }
    }
}
