using DFID.Sim.Application;
using DFID.Sim.Simulation;
using static DFID.Sim.Simulation.OverlapCases;

namespace DFID.Sim.Cli;

internal static class OverlapCommand
{
    public static void Run(string destination)
    {
        RunDirectory.Stage(destination, path =>
        {
            var observations = Generate().ToArray();
            var scores = observations.GroupBy(row => row.Overlap).Select(group =>
            {
                var intervals = group.Select(row => OverlapContrast.Intervals(row.First, row.Second,
                    Readings, row.Overlap, ReadSd, CalibrationSd)).ToArray();
                double independentCoverage = intervals.Count(i => i.Independent.Contains(Truth)) / (double)intervals.Length;
                double awareCoverage = intervals.Count(i => i.Aware.Contains(Truth)) / (double)intervals.Length;
                var first = intervals[0];
                return new { overlap = group.Key, count = intervals.Length, independentCoverage, awareCoverage,
                    expectedIndependent = first.Independent.ExpectedCoverage, expectedAware = first.Aware.ExpectedCoverage,
                    independentWidth = intervals.Average(i => i.Independent.Upper95 - i.Independent.Lower95),
                    awareWidth = intervals.Average(i => i.Aware.Upper95 - i.Aware.Lower95),
                    passed = Math.Abs(awareCoverage - 0.95) <= 0.015 &&
                        Math.Abs(independentCoverage - first.Independent.ExpectedCoverage) <= 0.015 };
            }).ToArray();
            var output = new RunDirectory(path);
            output.Save("experiment", new { schema = "dfid-overlap/1",
                protocolRevision = "11ae10a24929b14f211c3407decfb22d69eddea1",
                provenance = VolumeProvenance.Capture(), Readings, CalibrationSd, ReadSd, Truth });
            output.Save("observations", observations);
            output.Save("summary", scores);
            VolumeArtifacts.Seal(path);
        });
        Console.WriteLine(Files.Json(new { directory = destination }));
    }
}
