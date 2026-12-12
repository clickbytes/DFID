using System.Diagnostics;
using DFID.Sim.Application;
using DFID.Sim.Simulation;
using DFID.Sim.Machine;

namespace DFID.Sim.Cli;

internal record TrialTimes(long GenerationNs, long MeasurementNs, long InferenceNs, long ValidationNs,
    long ManagedBytes);
internal record VolumeTrial(double[] Density, VolumeReadings Readings, VolumeEstimate Column,
    VolumeEstimate Slabs, VolumeComparison Metrics, TrialTimes Times);

internal static class VolumeExperiment
{
    internal static VolumeTrial Run(VolumeOptions options)
    {
        long initial = GC.GetAllocatedBytesForCurrentThread();
        long t0 = Stopwatch.GetTimestamp();
        int n = options.Grid;
        var truth = VolumeGenerator.Generate(options.Universe, n, options.Seed, options.DistanceLy, options.ReceptionYear);
        long t1 = Stopwatch.GetTimestamp();
        double?[] Measure(int count) =>
            VolumeGenerator.Observe(truth, n, count, options.Seed, options.Noise, options.Missing);
        var readings = new VolumeReadings("dfid-volume-readings/1", n, options.Noise, Measure(1), Measure(4));
        long t2 = Stopwatch.GetTimestamp();
        var (column, slabs) = readings.Reconstruct();
        long t3 = Stopwatch.GetTimestamp();
        var metrics = VolumeAudit.Compare(truth, readings, column, slabs);
        long t4 = Stopwatch.GetTimestamp();
        static long Ns(long ticks) => (long)Math.Round(ticks * 1e9 / Stopwatch.Frequency);
        return new(truth, readings, column, slabs, metrics,
            new(Ns(t1-t0), Ns(t2-t1), Ns(t3-t2), Ns(t4-t3), GC.GetAllocatedBytesForCurrentThread() - initial));
    }

    internal static object ResourceSnapshot(IEnumerable<TrialTimes> times)
    {
        using var p = Process.GetCurrentProcess();
        return new
        {
            runtime = Environment.Version.ToString(), timerHz = Stopwatch.Frequency,
            processPeakBytes = p.PeakWorkingSet64, peakScope = "process through sampling, including exports and replay",
            trialScope = "wall clock including JIT and GC, current thread allocations, no file I/O or replay",
            trials = times
        };
    }

    internal static object CacheControl(int n) => new
    {
        scope = "independent int32 single-column-image benchmark, not float64 application traffic",
        profile = CacheProfile.Default, layouts = MemoryMatrix.Summarize(n)
    };
}
