namespace DFID.Sim.Application;

// The estimator accepts only this artifact. Scenario IDs, seeds and simulator state stay outside.
public sealed record VolumeReadings(string Schema, int Side, double NoiseSd, double?[] Columns, double?[] Slabs)
{
    public (VolumeEstimate Column, VolumeEstimate Slabs) Reconstruct()
    {
        if (Schema != "dfid-volume-readings/1" || Side is not (16 or 32 or 64 or 128))
            throw new ArgumentException("Expected version 1 volume readings at a supported resolution.");
        return (VolumeInference.Infer(Side, 1, Columns, NoiseSd), VolumeInference.Infer(Side, 4, Slabs, NoiseSd));
    }
}

public record VolumeMetrics(int Measured, int Total, int Unresolved, double SupportedFraction,
    double? VoxelRmse, double? VoxelMae, double? SlabRmse, double? SlabCoverage95,
    double? MaxReprojectionError, double? MeanIntervalWidth);

public record VolumeComparison(VolumeMetrics Column, VolumeMetrics Slabs, double? VoxelRmseGain,
    double? MaxNestedDiscrepancy, double? ProjectionIdentityError);

public static class VolumeAudit
{
    public static VolumeComparison Compare(double[] truth, VolumeReadings inputs, VolumeEstimate column,
        VolumeEstimate slabs)
    {
        var a = Score(truth, inputs.Side, 1, inputs.Columns, column);
        var b = Score(truth, inputs.Side, 4, inputs.Slabs, slabs);
        // Missing data can change the support between methods. Avoid comparing different subsets.
        double? gain = a.Measured == a.Total && b.Measured == b.Total ? a.VoxelRmse - b.VoxelRmse : null;
        if (inputs.NoiseSd != 0 || !gain.HasValue) return new(a, b, gain, null, null);
        // Independent consistency checks for nested, complete noiseless projections.
        double max = 0, between = 0;
        int area = inputs.Columns.Length;
        for (int ray = 0; ray < area; ray++)
        {
            double total = 0, whole = inputs.Columns[ray]!.Value;
            for (int index = ray; index < inputs.Slabs.Length; index += area)
            {
                double part = inputs.Slabs[index]!.Value;
                total += part;
                between += (part - whole) * (part - whole);
            }
            max = Math.Max(max, Math.Abs(total / 4 - whole));
        }
        double? difference = a.VoxelRmse * a.VoxelRmse - b.VoxelRmse * b.VoxelRmse;
        return new(a, b, gain, max, Math.Abs(difference!.Value - between / (4 * area)));
    }

    private static VolumeMetrics Score(double[] truth, int n, int slabs, double?[] readings, VolumeEstimate e)
    {
        int area = n * n, thickness = n / slabs;
        if (truth.Length != area * n || e.Mean.Length != readings.Length || readings.Length != area * slabs)
            throw new ArgumentException("Mismatched validation arrays.");
        double squared = 0, absolute = 0, groupSquared = 0, residual = 0, width = 0;
        int measured = 0, covered = 0, unresolved = 0;
        for (int i = 0; i < readings.Length; i++)
        {
            if (readings[i] is not double observed) continue;
            if (e.Mean[i] is not double estimate || e.Lower95[i] is not double lo || e.Upper95[i] is not double hi ||
                !(lo >= 0 && lo <= hi && hi <= 1 && estimate is >= 0 and <= 1))
                throw new InvalidOperationException("Inconsistent estimate on observed support.");
            int start = (i / area) * thickness * area + i % area;
            double sum = 0;
            for (int z = 0; z < thickness; z++)
            {
                double value = truth[start + z * area];
                double error = value - estimate;
                sum += value;
                squared += error * error;
                absolute += Math.Abs(error);
            }
            double target = sum / thickness;
            groupSquared += (estimate - target) * (estimate - target);
            if (target >= lo && target <= hi) covered++;
            if (e.Status[i].EndsWith("_DEPTH_UNRESOLVED", StringComparison.Ordinal)) unresolved++;
            residual = Math.Max(residual, Math.Abs(estimate - observed));
            width += hi - lo;
            measured++;
        }
        int count = measured * thickness;
        return measured == 0 ? new(0, readings.Length, 0, 0, null, null, null, null, null, null) :
            new(measured, readings.Length, unresolved, (double)measured / readings.Length,
                Math.Sqrt(squared / count), absolute / count, Math.Sqrt(groupSquared / measured),
                (double)covered / measured, residual, width / measured);
    }
}
