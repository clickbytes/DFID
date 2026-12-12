using System.Diagnostics;
using System.Security.Cryptography;
using DFID.Sim.Machine;

namespace DFID.Sim.Cli;

internal static class MemoryCommands
{
    public const string Usage = """
        dfid memory matrix SIDE
        dfid memory inspect SIDE column|plane|blocked soa|aos PROFILE
        dfid memory calibrate PROTOCOL
        """;

    public static void Run(string[] args)
    {
        switch (args)
        {
            case ["memory", "matrix", var size]:
                int n = int.Parse(size);
                Console.WriteLine(Files.Json(new
                {
                    scope = "cold synthetic cache", profile = CacheProfile.Default,
                    verifiedImageSum = LayoutBenchmark.Verify(n, 37201), rows = MemoryMatrix.Summarize(n)
                }));
                break;
            case ["memory", "inspect", var side, var order, var layout, var profile]:
                var settings = Files.Read<CacheProfile>(profile);
                Console.WriteLine(Files.Json(MemoryMatrix.Inspect(int.Parse(side), order, layout, settings)));
                break;
            case ["memory", "calibrate", var path]:
                Calibrate(path);
                break;
            default: throw new ArgumentException(Usage);
        }
    }

    private static void Calibrate(string path)
    {
        var protocol = Files.Read<LayoutProtocol>(path);
        string? tiering = Environment.GetEnvironmentVariable("DOTNET_TieredCompilation");
        if (tiering != "0") throw new ArgumentException("Use DOTNET_TieredCompilation=0.");
        string? Field(string file, string prefix) => File.Exists(file)
            ? File.ReadLines(file).FirstOrDefault(line => line.StartsWith(prefix, StringComparison.Ordinal)) : null;
        string? affinity = Field("/proc/self/status", "Cpus_allowed_list:")?.Split(':')[1].Trim();
        if (!int.TryParse(affinity, out int core))
            throw new ArgumentException("Pin the process to one logical CPU with taskset.");
        using var process = Process.GetCurrentProcess();
        var cpuStart = process.TotalProcessorTime;
        var start = Stopwatch.GetTimestamp();
        long allocated = GC.GetTotalAllocatedBytes(true);
        var screens = LayoutBenchmark.Run(protocol);
        long managedBytes = GC.GetTotalAllocatedBytes(true) - allocated;
        var elapsed = Stopwatch.GetElapsedTime(start);
        var cpuTime = process.TotalProcessorTime - cpuStart;
        var peakResidentBytes = process.PeakWorkingSet64;
        string Hash(string file) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(file)));
        Console.WriteLine(Files.Json(new
        {
            protocol, protocolSha256 = Hash(path), tiering, core,
            runtime = Environment.Version.ToString(), timerHz = Stopwatch.Frequency,
            binaries = Directory.GetFiles(AppContext.BaseDirectory, "*.dll").Order().Select(file =>
                new { name = Path.GetFileName(file), sha256 = Hash(file) }),
            cpu = Field("/proc/cpuinfo", "model name"),
            governor = Field($"/sys/devices/system/cpu/cpu{core}/cpufreq/scaling_governor", ""),
            measurementPhase = new { managedBytes, elapsedMs = elapsed.TotalMilliseconds,
                processCpuMs = cpuTime.TotalMilliseconds, peakResidentBytes },
            screens, passed = screens.All(s => s.Passed), ranking = (string?)null
        }));
    }
}
