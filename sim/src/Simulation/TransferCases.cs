using DFID.Sim.Application;

namespace DFID.Sim.Simulation;

public static class TransferCases
{
    private static readonly string[] Families = ["tilted-sheet", "hollow-shell", "transverse-bands"];

    public static IEnumerable<NoiseScore> Generate(double budget) =>
        NoiseCases.Generate(Families, Enumerable.Range(130000, 16), [0.02], budget, Truth);

    private static double[] Truth(string family, int seed)
    {
        const int side = ResolutionStudy.TruthSide;
        var stream = new VolumeStream("transfer-v1/" + family, seed);
        double Offset() => 0.16 * stream.Unit() - 0.08;
        double dx = Offset(), dy = Offset(), dz = Offset();
        double Coordinate(int i, double offset) => (i + 0.5) / side - 0.5 - offset;
        var result = new double[side * side * side];
        for (int iz = 0; iz < side; iz++)
        for (int iy = 0; iy < side; iy++)
        for (int ix = 0; ix < side; ix++)
        {
            double x = Coordinate(ix, dx), y = Coordinate(iy, dy), z = Coordinate(iz, dz);
            result[(iz * side + iy) * side + ix] = family switch
            {
                "tilted-sheet" => Math.Abs(z - 0.55*x + 0.3*y) < 0.035 ? 0.75 : 0.05,
                "hollow-shell" => x*x + y*y + z*z is >= 0.25*0.25 and < 0.31*0.31 ? 0.75 : 0.05,
                "transverse-bands" => 0.4 + 0.3*Math.Cos(Math.Tau*(11*x + 7*y)),
                _ => throw new ArgumentException("Unknown transfer family.")
            };
        }
        return result;
    }
}
