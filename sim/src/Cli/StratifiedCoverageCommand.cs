using DFID.Sim.Application;
using DFID.Sim.Simulation;

namespace DFID.Sim.Cli;

internal static class StratifiedCoverageCommand
{
    private static IEnumerable<CoverageCase> Cases()
    {
        const int side = 16, slabs = 4;
        foreach (string scene in VolumeStudy.Scenes)
        foreach (int seed in Enumerable.Range(100000, 32))
        {
            var truth = VolumeGenerator.Generate(scene, side, seed, 1000, 0);
            foreach (double sd in new[] {0.025, 0.05, 0.1})
            {
                var readings = VolumeGenerator.Observe(truth, side, slabs, seed, sd, 0);
                yield return CoverageAudit.Score(seed, scene, "uniform", side, slabs, sd, truth, readings,
                    VolumeInference.Infer(side, slabs, readings, sd));
                yield return CoverageAudit.Score(seed, scene, "sparse", side, slabs, sd, truth, readings,
                    SparseInference.Infer(side, slabs, readings, sd).Estimate);
            }
        }
    }

    public static void Run(string destination)
    {
        RunDirectory.Stage(destination, path =>
        {
            var output = new RunDirectory(path);
            output.Save("experiment", new { schema = "dfid-stratified-coverage/1",
                protocolRevision = "ebd35997e469c03b9b409103c087454a680c26cd",
                provenance = VolumeProvenance.Capture(), side = 16, slabs = 4, missingFraction = 0 });
            output.Save("scores", Cases().ToArray());
            VolumeArtifacts.Seal(path);
        });
        Console.WriteLine(Files.Json(new { directory = destination }));
    }
}
