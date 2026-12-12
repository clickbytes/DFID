using DFID.Sim.Machine;
using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;

namespace DFID.Sim.Cli;

internal static class HostTilingCommand
{
    private const string Digest = "bcbffdb5649f350feb2bea7bf0c4f1d6c221d54bb0a36e40bfe15381409e77b3";
    public static void Check() => Console.WriteLine(Files.Json(HostTilingStudy.Controls()));

    public static void Run(string path) =>
        HostCapture.Run<HostTilingProtocol, HostResults>(path, Digest, "B4", HostTilingStudy.Run);
}

internal static class HostCapture
{
    private static string Hash(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

    public static void Run<TDesign,TResult>(string path, string digest, string id, Func<TDesign,TResult> run)
    {
        byte[] raw = File.ReadAllBytes(path);
        if (Hash(raw) != digest) throw new ArgumentException($"Expected the frozen {id} protocol file.");
        var design = Files.Parse<TDesign>(raw);
        string? Read(string file, string prefix) => File.Exists(file)
            ? File.ReadLines(file).FirstOrDefault(line => line.StartsWith(prefix, StringComparison.Ordinal)) : null;
        string? affinity = Read("/proc/thread-self/status", "Cpus_allowed_list:")?.Split(':')[1].Trim();
        if (!int.TryParse(affinity, out int core))
            throw new ArgumentException("Pin the Linux process to one logical CPU via taskset.");
        string? tiering = Environment.GetEnvironmentVariable("DOTNET_TieredCompilation");
        var assembly = typeof(HostTilingStudy).Assembly;
        string? configuration = assembly.GetCustomAttribute<AssemblyConfigurationAttribute>()?.Configuration;
        if (tiering != "0" || configuration != "Release" || !BitConverter.IsLittleEndian)
            throw new ArgumentException("Require little-endian Release build and DOTNET_TieredCompilation=0.");

        using var process = Process.GetCurrentProcess();
        long allocated = GC.GetTotalAllocatedBytes(true);
        var cpuStart = process.TotalProcessorTime;
        var start = Stopwatch.GetTimestamp();
        var results = run(design);
        var wall = Stopwatch.GetElapsedTime(start);
        var cpuTime = process.TotalProcessorTime - cpuStart;
        long managedBytes = GC.GetTotalAllocatedBytes(true) - allocated;
        long peakResidentBytes = process.PeakWorkingSet64;
        if (affinity != Read("/proc/thread-self/status", "Cpus_allowed_list:")?.Split(':')[1].Trim())
            throw new InvalidOperationException("CPU affinity changed during capture.");

        Console.WriteLine(Files.Json(new
        {
            scope = "one sequential float64 CPU kernel, no virtual costs",
            hardwareRanking = (string?)null, design, protocolSha256 = digest, core, tiering, configuration,
            runtime = Environment.Version.ToString(), timerHz = Stopwatch.Frequency,
            build = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion,
            binaries = Directory.GetFiles(AppContext.BaseDirectory, "*.dll").Order().Select(file =>
                new {name = Path.GetFileName(file), sha256 = Hash(File.ReadAllBytes(file))}),
            cpu = Read("/proc/cpuinfo", "model name"),
            governor = Read($"/sys/devices/system/cpu/cpu{core}/cpufreq/scaling_governor", ""),
            phase = new {managedBytes, peakResidentBytes, elapsedMs = wall.TotalMilliseconds,
                processCpuMs = cpuTime.TotalMilliseconds},
            results
        }));
    }
}
