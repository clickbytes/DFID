using DFID.Sim.Core;

namespace DFID.Sim.Application;

public sealed record DetectorDiagnostics(int Valid, int Missing, double MaxRelativeFluxError,
    double MaxCalibrationError, double MaxDeterministicResidual, double? MeanZ, double? VarianceZ,
    double? MeanNominalResidual, bool Passed);

internal sealed class DetectorChecks
{
    private int valid, missing, stochastic;
    private double fluxError, calibrationError, deterministicError, meanZ, m2, nominalSum;

    public void Accumulate(Observation source, InstrumentSettings settings, Response effect, DetectorImage image)
    {
        double reference = settings.ElectronsPerUnit * source.Columns.Sum();
        fluxError = Math.Max(fluxError, Math.Abs(image.ExpectedElectrons.Sum() / reference - 1));
        for (int i = 0; i < image.ExpectedElectrons.Length; i++)
        {
            if (image.CalibratedElectrons[i] is not double observed)
            {
                missing++;
                continue;
            }
            valid++;
            double expected = image.ExpectedElectrons[i];
            double raw = image.RawCounts[i]!.Value;
            nominalSum += raw - expected;
            calibrationError = Math.Max(calibrationError, Math.Abs(raw - image.Gain * observed));
            double residual = observed - expected;
            double variance = effect is Response.Poisson or Response.Combined ? expected : 0;
            if (effect is Response.Read or Response.Combined) variance += settings.ReadSd * settings.ReadSd;
            if (variance == 0)
            {
                deterministicError = Math.Max(deterministicError, Math.Abs(residual));
                continue;
            }
            double z = residual / Math.Sqrt(variance);
            double delta = z - meanZ;
            meanZ += delta / ++stochastic;
            m2 += delta * (z - meanZ);
        }
    }

    public DetectorDiagnostics Report()
    {
        double? variance = stochastic < 2 ? null : m2 / (stochastic - 1);
        bool passed = valid > 0 && fluxError <= 1e-12 && calibrationError <= 1e-10 &&
                      deterministicError <= 1e-10 && (stochastic == 0 ||
                      stochastic >= 1024 && Math.Abs(meanZ) <= 0.10 && variance is >= 0.85 and <= 1.15);
        return new(valid, missing, fluxError, calibrationError, deterministicError,
            stochastic > 0 ? meanZ : null, variance, valid > 0 ? nominalSum / valid : null, passed);
    }
}
