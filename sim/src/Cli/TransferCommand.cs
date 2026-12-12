using DFID.Sim.Simulation;

namespace DFID.Sim.Cli;

internal static class TransferCommand
{
    public static void Run(string destination)
    {
        RunDirectory.Stage(destination, path =>
        {
            double[] budgets = [1024, 8192];
            var scores = budgets.SelectMany(budget => TransferCases.Generate(budget)
                .Select(score => new { budget, score })).ToArray();
            var output = new RunDirectory(path);
            output.Save("experiment", new { schema = "dfid-scene-transfer/1",
                protocolRevision = "5cf0da889cb4c6e12fb422efba4b1391e70503b7",
                provenance = VolumeProvenance.Capture(), budgets });
            output.Save("scores", scores);
            VolumeArtifacts.Seal(path);
        });
        Console.WriteLine(Files.Json(new { directory = destination }));
    }
}
