using DFID.Sim.Application;
using DFID.Sim.Simulation;

namespace DFID.Sim.Cli;

internal static class ResolutionCommand
{
    public static void Run(string destination)
    {
        RunDirectory.Stage(destination, path =>
        {
            var grids = ResolutionCases.Grids().ToArray();
            var pairs = DepthWitnessCases.Generate().ToArray();
            var controls = pairs.Where(p => p.Slabs == 1 && p.Occupancy == 0.5)
                .Select(p => new { p.Side, distinguished = DepthWitnessCases.Distinguishable(p) }).ToArray();
            var decision = ResolutionStudy.Review(grids, pairs, controls.All(c => c.distinguished));
            var output = new RunDirectory(path);
            output.Save("experiment", new {
                schema = "dfid-resolution/1",
                protocolRevision = "3f64b27a5370ff3ccea8abda30acad0f5ac6c04e",
                provenance = VolumeProvenance.Capture(),
                truthSide = ResolutionStudy.TruthSide, distanceLy = 1000, receptionYear = 0,
                noiseSd = 0, missingFraction = 0, controls
            });
            output.Save("scores", grids);
            output.Save("witnesses", pairs);
            output.Save("validation", decision);
            VolumeArtifacts.Seal(path);
        });
        Console.WriteLine(Files.Json(new { directory = destination }));
    }
}
