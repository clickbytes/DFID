using DFID.Sim.Core;

namespace DFID.Sim.Application;

public sealed class CalculateGeometry(Func<Cube, Geometry> calculate)
{
    public Geometry Run(Cube cube)
    {
        cube.Validate();
        return calculate(cube);
    }
}

public interface IProjector
{
    (Observation Data, Workload Trace) Project(int side, int seed, string sheet, bool marker);
}

public sealed class Observe(IProjector projector)
{
    public (Observation Data, Workload Trace) Run(int side, int seed, string sheet, bool marker)
    {
        if (side is < 2 or > 256 || sheet is not ("near" or "far"))
            throw new ArgumentException("Expected side 2..256 and near or far.");
        return projector.Project(side, seed, sheet, marker);
    }
}

public static class BlindInference
{
    public static Estimate Run(Observation data)
    {
        data.Validate();
        return new(data.NearColumnSum.HasValue ? "INFERRED" : "UNKNOWN",
            data.NearColumnSum switch { null => null, 0 => "far", _ => "near" }, data.Columns.Sum());
    }
}

public static class Evaluation
{
    public static bool? Correct(string truth, Estimate result)
    {
        if (truth is not ("near" or "far") || result.ColumnSum <= 0)
            throw new ArgumentException("Invalid truth or estimate.");
        return (result.Status, result.Depth) switch
        {
            ("UNKNOWN", null) => null,
            ("INFERRED", "near" or "far") => truth == result.Depth,
            _ => throw new ArgumentException("Inconsistent estimate.")
        };
    }
}

public record Timing(long ElapsedNs, long ReadNs, long ComputeNs, long WriteNs, long QueueNs);
public interface IReplay { Timing Run(Workload trace); }
