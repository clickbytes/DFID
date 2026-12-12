using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using DFID.Sim.Machine;
using DFID.Sim.Simulation;

namespace DFID.Sim.Cli;

internal static class CalibrationCommand
{
    public static void Run(string path)
    {
        var protocol = Files.Read<CalibrationProtocol>(path);
        protocol.Validate();
        using var process = Process.GetCurrentProcess();
        var cpuStart = process.TotalProcessorTime;
        var started = Stopwatch.GetTimestamp();
        long allocated = GC.GetTotalAllocatedBytes(true);
        var training = protocol.Training.Select(n => Measure(n, protocol)).ToArray();
        var cost = SequentialCost.Fit(training);
        var holdout = protocol.Holdout.Select(n => cost.Predict(Measure(n, protocol))).ToArray();
        bool reversed = SequentialCost.Reversed(holdout);
        long allocatedBytes = GC.GetTotalAllocatedBytes(true) - allocated;
        var elapsed = Stopwatch.GetElapsedTime(started);
        var cpuTime = process.TotalProcessorTime - cpuStart;
        string? ReadLine(string file, string prefix = "") =>
            File.Exists(file) ? File.ReadLines(file).FirstOrDefault(l => l.StartsWith(prefix, StringComparison.Ordinal)) : null;
        Console.WriteLine(Files.Json(new
        {
            protocol, schedule = "sequential-column-v1", runtime = Environment.Version.ToString(),
            cpu = ReadLine("/proc/cpuinfo", "model name"), affinity = ReadLine("/proc/self/status", "Cpus_allowed_list"),
            governorCpu0 = ReadLine("/sys/devices/system/cpu/cpu0/cpufreq/scaling_governor"),
            tiering = Environment.GetEnvironmentVariable("DOTNET_TieredCompilation"),
            measurementPhase = new { allocatedBytes, elapsedMs = elapsed.TotalMilliseconds,
                processCpuMs = cpuTime.TotalMilliseconds },
            timerHz = Stopwatch.Frequency, peakResidentBytes = process.PeakWorkingSet64,
            binaries = Directory.GetFiles(AppContext.BaseDirectory, "*.dll").Order().Select(file =>
                new { name = Path.GetFileName(file), sha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file))) }),
            cost, training = training.Select(cost.Predict), holdout, reversed,
            qualified = !reversed && holdout.All(x => x.MedianAbsolutePercentageError <= protocol.MaxMedianAbsolutePercentageError)
        }));
    }

    private static KernelRun Measure(int side, CalibrationProtocol settings)
    {
        int pixels = side * side, voxels = pixels * side;
        int batch = (65536 + voxels - 1) / voxels;
        var source = new int[voxels];
        var copy = new int[voxels];
        var image = new int[pixels];
        var random = new Random(settings.Seed);
        for (int i = 0; i < pixels; i++) source[i] = random.Next(1, 10);
        Samples MeasureBatches(Action operation)
        {
            for (int j = 0; j < settings.Warmup; j++) operation();
            var samples = new double[settings.Repetitions];
            for (int i = 0; i < samples.Length; i++)
            {
                long t = Stopwatch.GetTimestamp();
                for (int k = 0; k < batch; k++) operation();
                long ticks = Stopwatch.GetTimestamp() - t;
                if (ticks <= 0) throw new InvalidOperationException("Insufficient clock resolution.");
                samples[i] = ticks * 1e9 / Stopwatch.Frequency / batch;
            }
            return Samples.From(samples);
        }

        int sum = 0;
        var transfer = MeasureBatches(() => Array.Copy(source, copy, voxels));
        var compute = MeasureBatches(() => sum = Add(positive: source[0], count: voxels));
        var projection = MeasureBatches(() => ProjectionKernel.Project(side, source, image));
        if (sum != source[0] * voxels || !source.AsSpan().SequenceEqual(copy) ||
            !source.AsSpan(0, pixels).SequenceEqual(image))
            throw new InvalidOperationException("Kernel verification failed.");
        return new(side, batch, transfer, compute, projection);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int Add(int positive, int count)
    {
        int sum = 0;
        for (int i = 0; i < count; i++) sum += positive;
        return sum;
    }
}
