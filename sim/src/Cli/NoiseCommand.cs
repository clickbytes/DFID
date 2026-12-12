using DFID.Sim.Application;
using DFID.Sim.Simulation;

namespace DFID.Sim.Cli;

internal static class NoiseCommand
{
    public static void Run(string destination)
    {
        RunDirectory.Stage(destination, path =>
        {
            var rows = NoiseCases.Generate().ToArray();
            var scores = rows.ToDictionary(r => (r.Scene, r.Seed, r.Side, r.Slabs, r.ReferenceSd));
            var groups = rows.GroupBy(r => (r.Scene, r.Side, r.Slabs, r.ReferenceSd))
                .Select(g => new { g.Key.Scene, g.Key.Side, g.Key.Slabs, g.Key.ReferenceSd,
                    meanRmse = g.Average(r => r.Rmse) }).ToArray();
            var contrasts = from k in new[] {1, 4}
                from sd in NoiseStudy.NoiseLevels
                let gains = NoiseStudy.Seeds.Select(seed => VolumeStudy.Scenes.Where(s => s != "uniform")
                    .Average(s => scores[(s, seed, 16, k, sd)].Rmse - scores[(s, seed, 64, k, sd)].Rmse)).ToArray()
                select new { slabs = k, referenceSd = sd, meanGain = gains.Average(),
                    positiveClusters = gains.Count(x => x > 1e-12), minGain = gains.Min(),
                    consistent = gains.All(x => x > 1e-12) };
            var output = new RunDirectory(path);
            output.Save("experiment", new { schema = "dfid-noise/1",
                protocolRevision = "f3fb6b02a186889068ff2296d4da3f3bb3bda41b",
                provenance = VolumeProvenance.Capture(), NoiseStudy.FieldBudget, NoiseStudy.Setup,
                NoiseStudy.ReadFraction, truthSide = ResolutionStudy.TruthSide });
            output.Save("scores", rows);
            output.Save("summary", new { groups, contrasts = contrasts.ToArray() });
            VolumeArtifacts.Seal(path);
        });
        Console.WriteLine(Files.Json(new { directory = destination }));
    }
}
