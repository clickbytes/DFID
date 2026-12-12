using System.Globalization;

namespace DFID.Sim.Cli;

internal sealed class ExperimentOptions
{
    private readonly Dictionary<string, string> flags = new(StringComparer.Ordinal);

    internal ExperimentOptions(string[] args)
    {
        for (int i = 0; i < args.Length; i += 2)
            if (i + 1 == args.Length || !args[i].StartsWith("--", StringComparison.Ordinal) ||
                string.IsNullOrWhiteSpace(args[i+1]) || args[i+1].StartsWith("--", StringComparison.Ordinal) ||
                !flags.TryAdd(args[i], args[i+1]))
                throw new ArgumentException("Supply unique --option value pairs.");
    }

    internal string Take(string name, string fallback) => flags.Remove("--" + name, out var value) ? value : fallback;
    internal int Int(string name, string fallback) => int.Parse(Take(name, fallback), CultureInfo.InvariantCulture);
    internal double Number(string name, string fallback) =>
        double.Parse(Take(name, fallback), NumberStyles.Float, CultureInfo.InvariantCulture);

    internal double Distance()
    {
        string distance = Take("distance", "1000ly");
        if (!distance.EndsWith("ly", StringComparison.Ordinal))
            throw new ArgumentException("Distance requires a ly suffix.");
        return double.Parse(distance[..^2], NumberStyles.Float, CultureInfo.InvariantCulture);
    }

    internal string Output()
    {
        string output = Take("output", "results");
        if (flags.Count > 0) throw new ArgumentException($"Unknown option {flags.Keys.First()}.");
        return output;
    }
}
