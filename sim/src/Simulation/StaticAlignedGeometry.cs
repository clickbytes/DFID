using DFID.Sim.Core;

namespace DFID.Sim.Simulation;

public static class StaticAlignedGeometry
{
    public static Geometry Calculate(Cube c)
    {
        double near = c.CenterDistanceLy - c.SideLy / 2, far = c.CenterDistanceLy + c.SideLy / 2;
        return new(near, far, c.ReceptionYear - near, c.ReceptionYear - c.CenterDistanceLy,
            c.ReceptionYear - far, c.SideLy, c.SideLy / c.CenterDistanceLy * 10800 / Math.PI,
            c.ReferenceCoordinateYear, Cube.Frame, false, false);
    }
}
