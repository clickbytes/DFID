using System.Security.Cryptography;
using DFID.Sim.Application;

namespace DFID.Sim.Cli;

internal static class VolumeArtifacts
{
    private static object Representation(VolumeEstimate e, int depth)
    {
        // Choose a single illustrative nonuniform pair with the largest available ambiguity.
        int index = -1;
        double best = 0;
        for (int i = 0; i < e.Mean.Length; i++)
            if (e.Mean[i] is double m && Math.Min(m, 1-m) > best)
            {
                best = Math.Min(m, 1-m);
                index = i;
            }
        object? example = null;
        if (index >= 0)
        {
            var (near, far) = VolumeInference.Alternatives(depth, e.Mean[index]!.Value);
            example = new { index, near, far };
        }
        return new { thickness = depth, e.Mean, normalizedSlabIntensity = e.NearProbability, example };
    }

    private static object Intervals(VolumeEstimate e, int side, int depth, double?[] readings, double sd)
    {
        // Each observed disjoint slab supplies one independent row of the projection matrix.
        int area = side * side;
        var rankPerRay = new int[area];
        for (int i = 0; i < readings.Length; i++)
            if (readings[i].HasValue) rankPerRay[i % area]++;
        // Separate intervals for the slab mean from the set of possible values of any one
        // constituent voxel. The latter is a feasibility envelope, not a posterior interval.
        var lower = e.Lower95.Select(x => x.HasValue ? Math.Max(0, depth * x.Value - (depth-1)) : (double?)null);
        var upper = e.Upper95.Select(x => x.HasValue ? Math.Min(1, depth * x.Value) : (double?)null);
        return new { rankPerRay, nullityPerRay = rankPerRay.Select(rank => side - rank),
            e.Lower95, e.Upper95, e.Status, voxelEnvelopeLow = lower, voxelEnvelopeHigh = upper,
            confidenceSets = readings.Select(r => MeasurementInterval.From(r, sd)) };
    }

    public static (object Reconstruction, object Uncertainty) Format(VolumeReadings inputs, VolumeEstimate column, VolumeEstimate slabs)
    {
        int n = inputs.Side;
        var reconstruction = new
        {
            schema = "dfid-volume-estimate/1", side = n, order = "slab,y,x",
            representation = "broadcast mean through each slab", unit = "dimensionless", evidence = "model-dependent",
            depthConvention = "near to far, conditional slab intensity shares",
            column = Representation(column, n), slabs = Representation(slabs, n/4)
        };
        var uncertainty = new
        {
            schema = "dfid-volume-uncertainty/1", side = n, scope = "central 95% posterior slab intervals plus separate known-noise confidence sets",
            column = Intervals(column, n, n, inputs.Columns, inputs.NoiseSd), slabs = Intervals(slabs, n, n/4, inputs.Slabs, inputs.NoiseSd)
        };
        return (reconstruction, uncertainty);
    }

    public static void Save(string directory, VolumeOptions options, VolumeTrial run)
    {
        int n = options.Grid;
        var output = new RunDirectory(directory);
        var epochs = Enumerable.Range(0,n).Select(z => options.ReceptionYear - options.DistanceLy -
            ((z + 0.5)/n - 0.5));
        Files.Write(Path.Combine(directory, "ground-truth.json"), new
        {
            schema = "dfid-synthetic-density/1", side = n, sideLy = 1, order = "z,y,x", unit = "dimensionless",
            frame = "flat parallel rays", emissionYears = epochs, run.Density
        });
        var (estimate, intervals) = Format(run.Readings, run.Column, run.Slabs);
        output.Save("observations", run.Readings);
        output.Save("reconstruction", estimate);
        output.Save("uncertainty", intervals);
        output.Save("validation", run.Metrics);
    }

    public static void Seal(string directory)
    {
        var hashes = Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories)
            .Order(StringComparer.Ordinal).Select(file =>
            {
                using var input = File.OpenRead(file);
                var digest = Convert.ToHexStringLower(SHA256.HashData(input));
                return $"{digest}  {Path.GetRelativePath(directory,file).Replace(Path.DirectorySeparatorChar,'/')}";
            }).ToArray();
        File.WriteAllLines(Path.Combine(directory, "SHA256SUMS"), hashes);
    }
}
