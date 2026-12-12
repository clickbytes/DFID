namespace DFID.Sim.Application;

public static class OverlapContrast
{
    public static (GlobalInterval Independent, GlobalInterval Aware) Intervals(
        double first, double second, int count, int overlap, double readSd, double calibrationSd)
    {
        if (count < 1 || overlap < 0 || overlap > count ||
            !double.IsFinite(first) || !double.IsFinite(second) ||
            !(readSd > 0 && double.IsFinite(readSd)) ||
            !(calibrationSd >= 0 && double.IsFinite(calibrationSd)))
            throw new ArgumentException("Expected finite patch means, valid overlap and finite noise scales.");

        double read = readSd * readSd;
        double calibration = calibrationSd * calibrationSd;
        double marginal = Math.Sqrt(2 * (read + calibration) / count);
        double aware = Math.Sqrt(2 * (read + calibration * ((count - overlap) / (double)count)) / count);
        double delta = second - first;
        if (!(aware > 0 && double.IsFinite(marginal) && double.IsFinite(delta)))
            throw new ArgumentException("Contrast or variance exceeds the numeric range.");

        return (GlobalInterval.Create(delta, marginal, aware), GlobalInterval.Create(delta, aware, aware));
    }
}
