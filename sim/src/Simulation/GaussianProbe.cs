using DFID.Sim.Core;

namespace DFID.Sim.Simulation;

public sealed class GaussianProbe(Random noise)
{
    public NoisyObservation Measure(Observation ideal, double sd)
    {
        ideal.Validate();
        if (ideal.NearColumnSum is not int near || !(sd > 0) || !double.IsFinite(sd * sd) || sd * sd == 0)
            throw new ArgumentException("Need an ideal probe and a positive SD with representable variance.");
        double mean = (double)near / ideal.Columns.Sum();
        double gaussian = Math.Sqrt(-2 * Math.Log(1 - noise.NextDouble())) * Math.Cos(Math.Tau * noise.NextDouble());
        var observation = new NoisyObservation(ideal.Side, ideal.Columns, mean + sd * gaussian, sd * sd);
        observation.Validate();
        return observation;
    }
}
