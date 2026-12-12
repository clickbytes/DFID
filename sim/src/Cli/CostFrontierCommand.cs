using DFID.Sim.Simulation;

namespace DFID.Sim.Cli;

internal static class CostFrontierCommand
{
    public static void Run(string destination)
    {
        RunDirectory.Stage(destination, path =>
        {
            double[] budgets = [1024, 2048, 4096, 8192];
            var scores = budgets.SelectMany(budget => NoiseCases.Generate(
                Enumerable.Range(120000, 16), [0.02], budget)
                .Select(score => new { budget, score })).ToArray();
            var output = new RunDirectory(path);
            output.Save("experiment", new { schema = "dfid-cost-frontier/1",
                protocolRevision = "6b70af745329981d491212ec4f719a9d9531aa66",
                provenance = VolumeProvenance.Capture(), budgets });
            output.Save("scores", scores);
            VolumeArtifacts.Seal(path);
        });
        Console.WriteLine(Files.Json(new { directory = destination }));
    }
}
