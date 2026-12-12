namespace DFID.Sim.Application;

public static class EpochUncertainty
{
    public static (GlobalInterval Reduced, GlobalInterval Complete) Intervals(
        double observedPosition, double observedVelocity, double years,
        double positionSd, double velocitySd, double accelerationSd)
    {
        if (!double.IsFinite(observedPosition) || !double.IsFinite(observedVelocity) ||
            !(years >= 0 && double.IsFinite(years)) || !(positionSd > 0) ||
            !(velocitySd >= 0) || !(accelerationSd >= 0))
            throw new ArgumentException("Expected finite observations, nonnegative time and valid uncertainty.");

        double centre = observedPosition + years * observedVelocity;
        double reduced = double.Hypot(positionSd, years * velocitySd);
        double complete = double.Hypot(reduced, 0.5 * years * (years * accelerationSd));
        if (!(reduced > 0 && double.IsFinite(complete) && double.IsFinite(centre)))
            throw new ArgumentException("Forecast value or uncertainty exceeds the numeric range.");

        return (GlobalInterval.Create(centre, reduced, complete),
            GlobalInterval.Create(centre, complete, complete));
    }
}
