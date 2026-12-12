using System.Text.Json;
using DFID.Sim.Core;
using DFID.Sim.Application;
using static DFID.Sim.Cli.Files;

namespace DFID.Sim.Cli;

internal static class SheetCommands
{
    private const string ObservationSchema = "dfid-noisy-observation/1";
    private const string EstimateSchema = "dfid-probability-estimate/1";
    private record Versioned<T>(string Schema, T Data);

    public static string Generate(Observe observe, int side, int seed, string sheet, bool marker, string dir)
    {
        var run = observe.Run(side, seed, sheet, marker);
        RunDirectory.Create(dir, output =>
        {
            output.Save("truth", sheet);
            output.Save("observation", run.Data);
            output.Save("trace", run.Trace);
            output.Save("manifest", new { model = "static-sheet-v1", seed, run.Data.Side,
                probe = marker, runtime = Environment.Version.ToString() });
        });
        return Json(new { directory = dir, synthetic = true });
    }

    public static string Noisy(Observe observe, int side, int seed, string sheet, int noiseSeed, double sd,
        Func<Observation, double, NoisyObservation> measure, string dir)
    {
        // Seeded System.Random treats opposite signed seeds as equivalent.
        if (Math.Abs((long)noiseSeed) == Math.Abs((long)seed) ||
            noiseSeed is int.MinValue or int.MaxValue || seed is int.MinValue or int.MaxValue)
            throw new ArgumentException("Choose distinct scene and noise stream magnitudes below Int32.MaxValue.");
        var run = observe.Run(side, seed, sheet, true);
        var data = measure(run.Data, sd);
        RunDirectory.Create(dir, output =>
        {
            output.Save("truth", sheet);
            output.Save("observation", new Versioned<NoisyObservation>(ObservationSchema, data));
            output.Save("trace", run.Trace);
            output.Save("manifest", new { model = "noisy-sheet-v1", seed, side, noiseSeed, sd,
                runtime = Environment.Version.ToString() });
        });
        return Json(new { directory = dir, synthetic = true });
    }

    private static bool HasSchema(byte[] bytes)
    {
        using var root = JsonDocument.Parse(bytes);
        return root.RootElement.ValueKind == JsonValueKind.Object && root.RootElement.TryGetProperty("schema", out _);
    }

    private static T Unwrap<T>(byte[] bytes, string schema)
    {
        var input = Parse<Versioned<T>>(bytes);
        if (input.Schema != schema || input.Data is null) throw new JsonException("Unsupported schema or null data.");
        return input.Data;
    }

    public static string Reconstruct(string path)
    {
        var bytes = File.ReadAllBytes(path);
        if (!HasSchema(bytes)) return Json(BlindInference.Run(Parse<Observation>(bytes)));
        var result = ProbeInference.Run(Unwrap<NoisyObservation>(bytes, ObservationSchema));
        return Json(new Versioned<ProbabilityEstimate>(EstimateSchema, result));
    }

    public static string Evaluate(string truth, string path)
    {
        var bytes = File.ReadAllBytes(path);
        var label = Read<string>(truth);
        if (!HasSchema(bytes)) return Json(new { correct = Evaluation.Correct(label, Parse<Estimate>(bytes)) });
        return Json(ProbeEvaluation.Run(label, Unwrap<ProbabilityEstimate>(bytes, EstimateSchema)));
    }
}
