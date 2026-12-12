namespace DFID.Sim.Application;

// Externally supplied inventory totals, all in the same declared budget unit.
public sealed record Balance(double Before, double NetChange, double After);
public sealed record Prediction(string Scene, double? Initial, double? Truth, double? Baseline,
    double? Forecast, double? Lower95, double? Upper95, Balance? Budget);
public sealed record EpochBatch(double Years, Prediction[] Cases);
public sealed record ForecastInput(string Schema, bool Synthetic, string Variable, string Unit,
    string Frame, double OriginYear, string ModelId, string SourceId, string BaselineId, string BudgetUnit,
    double MinCoverage, double MaxBalanceError, EpochBatch[] Horizons);
public sealed record ForecastMetrics(double PersistenceMse, double BaselineMse, double ForecastMse,
    double MeanGain, double Coverage95, double MaxBalanceError);
public sealed record HorizonResult(double Years, int Count, string Status, string Reason, ForecastMetrics? Metrics);
public sealed record ForecastResult(bool Synthetic, string Variable, string Unit, string Frame,
    double OriginYear, string ModelId, string SourceId, string BaselineId, string BudgetUnit,
    double? SupportedThroughYears, double? FirstFailedYears, HorizonResult[] Horizons);

public static class ForecastAudit
{
    public static ForecastResult Run(ForecastInput input)
    {
        if (input.Schema != "dfid-forecast-audit/1" ||
            new[] { input.Variable, input.Unit, input.Frame, input.ModelId, input.SourceId, input.BaselineId,
                input.BudgetUnit }.Any(string.IsNullOrWhiteSpace) ||
            !double.IsFinite(input.OriginYear) || !double.IsFinite(input.MaxBalanceError) ||
            input.MaxBalanceError < 0 || !double.IsFinite(input.MinCoverage) ||
            input.MinCoverage is <= 0 or > 1 || input.Horizons is not { Length: > 0 })
            throw new ArgumentException("Expected forecast metadata, valid thresholds and horizons.");

        var results = new List<HorizonResult>();
        double? through = null, failed = null;
        double previous = 0;
        Dictionary<string, double?>? initial = null;
        foreach (var batch in input.Horizons)
        {
            if (batch is null || !double.IsFinite(batch.Years) || batch.Years <= previous ||
                !double.IsFinite(input.OriginYear + batch.Years) || batch.Cases is not { Length: > 0 } ||
                batch.Cases.Any(c => c is null || string.IsNullOrWhiteSpace(c.Scene) || c.Lower95 > c.Upper95))
                throw new ArgumentException("Expected increasing positive horizons and valid prediction rows.");
            previous = batch.Years;
            var current = batch.Cases.ToDictionary(c => c.Scene, c => c.Initial);
            initial ??= current;
            if (initial.Count != current.Count ||
                current.Any(kv => !initial.TryGetValue(kv.Key, out double? value) || value != kv.Value))
                throw new ArgumentException("Keep the same scenes and initial observations at every horizon.");

            string reason = failed.HasValue ? "after-first-failure" : "missing-evidence";
            ForecastMetrics? metrics = null;
            if (!failed.HasValue && batch.Cases.All(Complete))
            {
                metrics = Measure(batch.Cases);
                reason = metrics.MaxBalanceError > input.MaxBalanceError ? "conservation" :
                    metrics.Coverage95 < input.MinCoverage ? "coverage" :
                    metrics.MeanGain <= 0 ? "persistence" :
                    metrics.ForecastMse >= metrics.BaselineMse ? "simple-baseline" : "criteria-met";
            }
            bool passes = reason == "criteria-met";
            if (passes) through = batch.Years;
            else failed ??= batch.Years;
            results.Add(new(batch.Years, batch.Cases.Length, passes ? "SUPPORTED" : "UNKNOWN", reason, metrics));
        }
        return new(input.Synthetic, input.Variable, input.Unit, input.Frame, input.OriginYear, input.ModelId,
            input.SourceId, input.BaselineId, input.BudgetUnit, through, failed, results.ToArray());
    }

    private static bool Complete(Prediction c) =>
        c.Initial.HasValue && c.Truth.HasValue && c.Baseline.HasValue && c.Forecast.HasValue &&
        c.Lower95.HasValue && c.Upper95.HasValue && c.Budget is not null;

    private static ForecastMetrics Measure(Prediction[] cases)
    {
        static double Loss(double? value, double? truth)
        {
            double error = value!.Value - truth!.Value;
            return error * error;
        }
        var persistence = cases.Average(c => Loss(c.Initial, c.Truth));
        var baseline = cases.Average(c => Loss(c.Baseline, c.Truth));
        var model = cases.Average(c => Loss(c.Forecast, c.Truth));
        var gain = cases.Average(c => Loss(c.Initial, c.Truth) - Loss(c.Forecast, c.Truth));
        var coverage = cases.Average(c => c.Truth >= c.Lower95 && c.Truth <= c.Upper95 ? 1d : 0d);
        var residual = cases.Max(c => Math.Abs(c.Budget!.After - c.Budget.Before - c.Budget.NetChange));
        if (!new[] { persistence, baseline, model, gain, residual }.All(double.IsFinite))
            throw new ArgumentException("Unsupported forecast magnitude.");
        return new(persistence, baseline, model, gain, coverage, residual);
    }
}
