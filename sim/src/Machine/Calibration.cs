namespace DFID.Sim.Machine;

public record CalibrationProtocol(string Schema, int[] Training, int[] Holdout, int Warmup, int Repetitions,
    double MaxMedianAbsolutePercentageError, int Seed)
{
    public void Validate()
    {
        if (Schema != "dfid-m06/1" || Training is not { Length: >= 2 and <= 12 } ||
            Holdout is not { Length: >= 2 and <= 12 } || Warmup is < 1 or > 100 ||
            Repetitions is < 30 or > 200 || MaxMedianAbsolutePercentageError != 20 ||
            Training.Concat(Holdout).Any(n => n is < 8 or > 160) ||
            Training.Concat(Holdout).Distinct().Count() != Training.Length + Holdout.Length)
            throw new ArgumentException("Invalid M06 protocol, sample count or overlapping size sets.");
    }
}

public record Samples(double[] Ns, double Median, double P10, double P90)
{
    public static Samples From(double[] values)
    {
        var sorted = values.Order().ToArray();
        double Quantile(double q)
        {
            double at = q * (sorted.Length - 1);
            int i = (int)at;
            return sorted[i] + (at - i) * (sorted[(int)Math.Ceiling(at)] - sorted[i]);
        }
        return new(values, Quantile(.5), Quantile(.1), Quantile(.9));
    }
}

public record KernelRun(int Side, int Batch, Samples Copy, Samples Addition, Samples Projection)
{
    public int Voxels => Side * Side * Side;
    public long LogicalBytes => (Voxels + Side * Side) * sizeof(int);
}

public record Prediction(KernelRun Run, double TransferNs, double AdditionNs, double ProjectedNs,
    double ResidualNs, double MedianAbsolutePercentageError);

public record SequentialCost(double BytesPerNs, double AddsPerNs, double Multiplier)
{
    public static SequentialCost Fit(KernelRun[] training)
    {
        double Median(Func<KernelRun, double> f) => Samples.From(training.Select(f).ToArray()).Median;
        double bytes = Median(r => 2.0 * sizeof(int) * r.Voxels / r.Copy.Median);
        double adds = Median(r => r.Voxels / r.Addition.Median);
        return new(bytes, adds, Median(r => r.Projection.Median / (r.LogicalBytes / bytes + r.Voxels / adds)));
    }

    public Prediction Predict(KernelRun run)
    {
        double transfer = run.LogicalBytes / BytesPerNs, compute = run.Voxels / AddsPerNs;
        double estimate = Multiplier * (transfer + compute);
        double error = Samples.From(run.Projection.Ns.Select(ns => 100 * Math.Abs(estimate - ns) / ns).ToArray()).Median;
        return new(run, transfer, compute, estimate, run.Projection.Median - estimate, error);
    }

    public static bool Reversed(Prediction[] predictions) =>
        predictions.Any(a => predictions.Any(b =>
            a.Run.Projection.P90 < b.Run.Projection.P10 && a.ProjectedNs > b.ProjectedNs));
}
