namespace DFID.Sim.Core;

public sealed record Cube(double SideLy, double CenterDistanceLy, double ReceptionYear, double ReferenceCoordinateYear)
{
    public const string Frame = "fictional flat static aligned local coordinates";
    public void Validate()
    {
        if (!(SideLy > 0 && CenterDistanceLy > SideLy / 2 && double.IsFinite(CenterDistanceLy + SideLy)
            && double.IsFinite(ReceptionYear - (CenterDistanceLy + SideLy / 2))
            && double.IsFinite(ReferenceCoordinateYear)))
            throw new ArgumentException("Expected finite epochs, positive side and an external observer.");
    }
}

public sealed record Geometry(double NearLy, double FarLy, double NearYear, double CenterYear,
    double FarYear, double SpreadYears, double SmallAngleArcmin, double ReferenceYear,
    string Frame, bool DepthMeasured, bool ReferenceStateObserved);

public sealed record Observation(int Side, int[] Columns, int? NearColumnSum)
{
    public void Validate()
    {
        if (Side is < 2 or > 256 || Columns is null || Columns.Length != Side * Side ||
            Columns.Any(x => x is < 1 or > 9) ||
            NearColumnSum is int n && n != 0 && n != Columns.Sum())
            throw new ArgumentException("Invalid observation for the single-sheet model.");
    }
}
public sealed record Estimate(string Status, string? Depth, int ColumnSum);
public sealed record Workload(int Tiles, long ReadBytes, long Operations, long WriteBytes)
{
    public void Validate()
    {
        if (Tiles is < 1 or > 100000 || ReadBytes <= 0 || Operations <= 0 || WriteBytes <= 0)
            throw new ArgumentException("Expected 1..100000 equal tiles and positive per-tile costs.");
    }
}
