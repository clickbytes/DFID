using DFID.Sim.Machine;
using static DFID.Sim.Cli.Files;

namespace DFID.Sim.Cli;

internal static class StreamCommand
{
    private record Experiment(string Schema, Dictionary<string, CapturePolicy> Policies);

    public static void Run(string source, string protocol, string[] devices, string? evidence = null)
    {
        var stream = Read<FrameStream>(source);
        stream.Validate();
        var design = Read<Experiment>(protocol);
        if (design.Schema != "dfid-acquisition/1" || design.Policies is not { Count: >= 1 and <= 16 } ||
            design.Policies.Any(x => string.IsNullOrWhiteSpace(x.Key) || x.Value is null) ||
            (evidence is null && devices.Length is < 1 or > 16))
            throw new ArgumentException("Expected 1..16 named policies and 1..16 devices.");
        foreach (var policy in design.Policies.Values) policy.Validate(stream.Frames.Length);
        if (evidence != null)
        {
            Console.WriteLine(Json(MeasuredStream.Assess(evidence, stream, design.Policies)));
            return;
        }
        var trace = MachineTrace.From(stream.Frames[0]);
        var sweep = devices.Select(path =>
        {
            var profile = Read<BoundedProfile>(path);
            var service = new BoundedReplay(profile).Run(trace);
            var runs = design.Policies.ToDictionary(pair => pair.Key,
                pair => Acquisition.Run(stream, pair.Value, service.ElapsedNs));
            return new { profile, service, runs };
        }).ToArray();
        if (sweep.Select(row => row.profile.Device.Name).Distinct().Count() != sweep.Length)
            throw new ArgumentException("Duplicate profile names.");
        Console.WriteLine(Json(new
        {
            schema = "dfid-acquisition-report/1", scope = "virtual projection and storage",
            stream.QualityPassed, stream.FrameIntervalNs, frames = stream.Frames.Length,
            design, sweep, ranking = (string?)null,
            reason = stream.QualityPassed ? "uncalibrated virtual resources" : "failed instrument controls"
        }));
    }
}
