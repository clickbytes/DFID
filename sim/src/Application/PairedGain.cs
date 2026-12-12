namespace DFID.Sim.Application;

// Each value is an entire paired cluster. Restart the stream to keep draws aligned across conditions.
internal static class PairedGain
{
    internal static (double Lower, double Upper) Bootstrap(double[] gains, int resamples, int seed)
    {
        if (gains.Length < 2 || resamples < 2 || gains.Any(x => !double.IsFinite(x)))
            throw new ArgumentException("Expected finite paired cluster gains.");
        var random = new Random(seed);
        var boot = new double[resamples];
        for (int b = 0; b < boot.Length; b++)
        {
            double sum = 0;
            for (int i = 0; i < gains.Length; i++) sum += gains[random.Next(gains.Length)];
            boot[b] = sum / gains.Length;
        }
        Array.Sort(boot);
        double At(double p)
        {
            double pos = p * (boot.Length - 1);
            int i = (int)pos;
            return boot[i] + (pos-i) * (boot[i+1]-boot[i]);
        }
        return (At(.025), At(.975));
    }
}
