using DFID.Sim.Application;
using System.Globalization;

namespace DFID.Sim.Cli;

internal record VolumeOptions(string Universe, int Grid, double DistanceLy, double Noise, double Missing,
    string Machine, int Repetitions, int Seed, double ReceptionYear)
{
    public static (VolumeOptions Request, string Output) Parse(string[] args)
    {
        var flags = new Dictionary<string, string>(StringComparer.Ordinal);
        for (int i = 0; i < args.Length; i += 2)
            if (i + 1 == args.Length || !args[i].StartsWith("--", StringComparison.Ordinal) ||
                string.IsNullOrWhiteSpace(args[i+1]) || args[i+1].StartsWith("--", StringComparison.Ordinal) ||
                !flags.TryAdd(args[i], args[i+1]))
                throw new ArgumentException("Supply unique --option value pairs.");
        string Take(string name, string fallback) => flags.Remove("--" + name, out var value) ? value : fallback;
        static int Int(string s) => int.Parse(s, CultureInfo.InvariantCulture);
        static double Number(string s) => double.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture);
        string distance = Take("distance", "1000ly");
        if (!distance.EndsWith("ly", StringComparison.Ordinal))
            throw new ArgumentException("Distance requires a ly suffix.");
        var request = new VolumeOptions(Take("universe", "gaussian-cloud"), Int(Take("grid", "64")),
            Number(distance[..^2]), Number(Take("noise", "0.05")), Number(Take("missing", "0")),
            Take("machine", "cpu-reference"), Int(Take("repetitions", "1")), Int(Take("seed", "42")),
            Number(Take("reception-year", "0")));
        var output = Take("output", "results");
        if (flags.Count > 0) throw new ArgumentException($"Unknown option {flags.Keys.First()}.");
        request.Validate();
        return (request, output);
    }

    private void Validate()
    {
        if (!VolumeStudy.Scenes.Contains(Universe) || Grid is not (16 or 32 or 64 or 128) ||
            !(DistanceLy > .5 && double.IsFinite(ReceptionYear - DistanceLy) &&
              Noise is >= 0 and <= 1 && Missing is >= 0 and <= 1) ||
            Repetitions is < 1 or > 100 || Seed > int.MaxValue - (Repetitions - 1))
            throw new ArgumentException("Unsupported scene, resolution, units, noise, missing fraction or repetition range.");
        _ = VolumeReplay.Profile(Machine);
    }
}
