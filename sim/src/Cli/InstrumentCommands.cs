using System.Security.Cryptography;
using DFID.Sim.Application;
using DFID.Sim.Simulation;
using static DFID.Sim.Cli.Files;

namespace DFID.Sim.Cli;

internal static class InstrumentCommands
{
    public static void Run(string path, string directory)
    {
        if (Directory.Exists(directory) || File.Exists(directory))
            throw new ArgumentException("Choose a new instrument output directory.");
        var settings = Read<InstrumentSettings>(path);
        var run = new InstrumentStudy(new SheetProjector(), new InstrumentResponse()).Run(settings);
        var target = Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory));
        var staging = target + "." + Guid.NewGuid().ToString("N");
        Directory.CreateDirectory(staging);
        try
        {
            InstrumentArchive.Save(staging, settings, run);
            Directory.Move(staging, target);
        }
        finally
        {
            if (Directory.Exists(staging)) Directory.Delete(staging, true);
        }
        Console.WriteLine(Json(new { directory, run.QualityPassed, frames = run.Frames.Length }));
    }
}

internal static class InstrumentArchive
{
    public static void Save(string directory, InstrumentSettings settings, InstrumentStudyResult run)
    {
        void Write<T>(string name, T data) => File.WriteAllText(Path.Combine(directory, name + ".json"), Json(data));
        foreach (var subdirectory in new[] { "truth", "raw", "observations", "probes" })
            Directory.CreateDirectory(Path.Combine(directory, subdirectory));
        Write("settings", settings);
        Write("trace", run.Frames[0].Trace);
        Write("stream", new
        {
            schema = "dfid-s04-stream/1", run.QualityPassed, settings.FrameIntervalNs,
            frames = run.Frames.Select(f => f.Trace)
        });

        var mapping = new List<object>();
        for (int i = 0; i < run.Frames.Length; i++)
        {
            var frame = run.Frames[i];
            string id = i.ToString("D3");
            var responses = frame.Images.ToDictionary(x => x.Key.ToString().ToLowerInvariant(), x => x.Value);
            Write($"truth/{id}", new
            {
                frame.Depth, frame.Seed, frame.Scene.Columns,
                expected_electrons = responses.ToDictionary(x => x.Key, x => x.Value.ExpectedElectrons)
            });
            Write($"raw/{id}", responses.ToDictionary(x => x.Key, x => new
            {
                x.Value.Side, x.Value.Gain, x.Value.RawCounts
            }));
            Write($"observations/{id}", responses.ToDictionary(x => x.Key, x => new
            {
                x.Value.Side, x.Value.CalibratedElectrons
            }));
            Write($"probes/{id}", new { frame.Scene.NearColumnSum });
            mapping.Add(new { frame_id = i, observation = $"observations/{id}.json" });
        }
        Write("report", new
        {
            schema = "dfid-s04-report/1", scope = "synthetic development controls",
            runtime = Environment.Version.ToString(), trace_scope = "static CPU projection only",
            run.QualityPassed, run.EquivalentImages, run.ProbeCorrect, run.Cases, mapping
        });
        var checksums = Directory.EnumerateFiles(directory, "*.json", SearchOption.AllDirectories)
            .Order(StringComparer.Ordinal).Select(file =>
                $"{Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(file)))}  {Path.GetRelativePath(directory, file)}");
        File.WriteAllLines(Path.Combine(directory, "SHA256SUMS"), checksums);
    }
}
