using DFID.Sim.Application;
using static DFID.Sim.Simulation.EpochCases;

namespace DFID.Sim.Cli;

internal static class EpochCommand
{
    public static void Run(string destination)
    {
        RunDirectory.Stage(destination, path =>
        {
            var cases = Generate().ToArray();
            var summary = new[] {0, 10, 100, 300, 1000}.Select(years =>
            {
                var intervals = cases.Select(c => EpochUncertainty.Intervals(c.ObservedPosition, c.ObservedVelocity,
                    years, PositionSd, VelocitySd, AccelerationSd)).ToArray();
                var targets = cases.Select(c => c.Truth(years)).ToArray();
                var first = intervals[0];
                double reducedCoverage = intervals.Zip(targets).Average(p => p.First.Reduced.Contains(p.Second) ? 1d : 0d);
                double completeCoverage = intervals.Zip(targets).Average(p => p.First.Complete.Contains(p.Second) ? 1d : 0d);
                double rmse = Math.Sqrt(cases.Zip(targets).Average(pair =>
                {
                    double error = pair.First.ObservedPosition + years * pair.First.ObservedVelocity - pair.Second;
                    return error * error;
                }));
                return new { years, targetYear = OriginYear + years, rmse,
                    reducedCoverage, completeCoverage, expectedReduced = first.Reduced.ExpectedCoverage,
                    expectedComplete = first.Complete.ExpectedCoverage,
                    reducedWidth = 2 * 1.959963984540054 * first.Reduced.StandardError,
                    completeWidth = 2 * 1.959963984540054 * first.Complete.StandardError,
                    passed = Math.Abs(reducedCoverage - first.Reduced.ExpectedCoverage) <= 0.015 &&
                        Math.Abs(completeCoverage - 0.95) <= 0.015 };
            }).ToArray();
            var output = new RunDirectory(path);
            output.Save("experiment", new { schema = "dfid-epoch-uncertainty/1",
                protocolRevision = "117b5ae968da1086b735c18bceac7d2279e716d4",
                provenance = VolumeProvenance.Capture(), OriginYear, PositionSd, VelocitySd, AccelerationSd,
                variable = "synthetic tracer position", unit = "synthetic distance units" });
            output.Save("cases", cases);
            output.Save("summary", summary);
            VolumeArtifacts.Seal(path);
        });
        Console.WriteLine(Files.Json(new { directory = destination }));
    }
}
