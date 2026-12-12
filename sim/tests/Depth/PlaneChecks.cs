using DFID.Sim.Application;

internal static class PlaneChecks
{
    private static void Require(bool ok, string detail)
    {
        if (!ok) throw new InvalidOperationException(detail);
    }

    private static void Reject<T>(Action operation) where T : Exception
    {
        try { operation(); }
        catch (T) { return; }
        throw new InvalidOperationException($"Expected {typeof(T).Name}.");
    }

    public static void Run()
    {
        foreach (int k in new[] { 1, 4 })
        {
            Compare(k, .025, [.7], 0);
            Compare(k, .25, [-.1], 1);
            Compare(k, .05, [-4, 5, -.03, .03, .6, .99, 0, .01], null);
        }
        InvalidInputs();
        Console.WriteLine("PASS compact and dense plane scoring, both prior endpoints, tails and invalid data");
    }

    private static void Compare(int k, double sd, double[] pattern, int? endpoint)
    {
        const int n = 8, area = n*n;
        int depth = n/k;
        var truth = new double[n*area];
        var targets = new double[area*k];
        var observed = new double?[area*k];
        for (int j = 0; j < targets.Length; j++)
        {
            observed[j] = pattern[j % pattern.Length];
            for (int dz = 0; dz < depth; dz++)
            {
                int index = (j/area*depth + dz)*area + j%area;
                double x = (j%5) switch { 0 => 0, 1 => 1, _ => ((j + dz) % 9)/8.0 };
                truth[index] = x;
                targets[j] += x/depth;
            }
        }

        var uniform = VolumeInference.Infer(n, k, observed, sd);
        var sparse = SparseInference.Infer(n, k, observed, sd);
        var fit = new PlaneEstimates(n, k, observed, sd);
        Require(fit.Weight == sparse.Weight && fit.Iterations == sparse.Iterations &&
            (endpoint is null ? fit.Weight is > 0 and < 1 && fit.Iterations == 48 :
                fit.Weight == endpoint && fit.Iterations == 0), "Compact prior mismatch.");
        var audit = new PlaneAudit(targets, fit);
        // Observations are released to the caller once the audit is constructed.
        var confidence = observed.Select(x => MeasurementInterval.From(x, sd)).ToArray();
        Array.Clear(observed);
        for (int z = 0; z < n; z++) audit.Add(z, truth.AsSpan(z*area, area));
        var result = audit.Finish();
        Require(result.Count == targets.Length && result.Slabs == k &&
            result.ConfidenceHits == confidence.Where((c, i) => c.Contains(targets[i]) == true).Count() &&
            result.EmptyConfidenceSets == confidence.Count(c => c.Status == "EMPTY"), "Confidence support mismatch.");
        if (endpoint is null) Require(result.EmptyConfidenceSets > 0, "Missing disjoint tail control.");
        double oracle = truth.Select((x, i) => Math.Pow(x - targets[i/(area*depth)*area + i%area], 2)).Average();
        Require(Math.Abs(result.OracleMse - oracle) < 1e-14, "Oracle MSE mismatch.");

        void Match(VolumeEstimate estimate, PlaneError actual)
        {
            var dense = DepthScore.Evaluate(n, k, truth, estimate);
            double mse = targets.Select((x, i) => Math.Pow(x - estimate.Mean[i]!.Value, 2)).Average();
            Require(Math.Abs(dense.VoxelRmse - actual.VoxelRmse) < 1e-13 &&
                Math.Abs(mse - actual.MeanMse) < 1e-13 && actual.IdentityError <= 1e-13 &&
                dense.Low.Hits + dense.Other.Hits == actual.PosteriorHits, "Dense and compact scoring differ.");
        }
        Match(uniform, result.Baseline);
        Match(sparse.Estimate, result.Sparse);
    }

    private static void InvalidInputs()
    {
        double?[] readings = [0, .2, .5, 1];
        var fit = new PlaneEstimates(2, 1, readings, .05);
        Reject<ArgumentNullException>(() => new PlaneEstimates(2, 1, null!, .05));
        Reject<ArgumentNullException>(() => new PlaneAudit(null!, fit));
        Reject<ArgumentNullException>(() => new PlaneAudit(new double[4], null!));
        foreach (double sd in new[] { 0, .024, .251, double.NaN, double.PositiveInfinity })
            Reject<ArgumentOutOfRangeException>(() => new PlaneEstimates(2, 1, readings, sd));
        foreach (double? bad in new double?[] { null, double.NaN, double.NegativeInfinity, -4.01, 5.01 })
            Reject<ArgumentException>(() => new PlaneEstimates(2, 1, [0, 0, 0, bad], .05));
        Reject<ArgumentException>(() => new PlaneEstimates(2, 4, readings, .05));
        Reject<ArgumentException>(() => new PlaneEstimates(2, 1, readings[..3], .05));
        Reject<ArgumentException>(() => new PlaneAudit(new double[3], fit));

        var audit = new PlaneAudit(new double[4], fit);
        Reject<InvalidOperationException>(() => audit.Finish());
        Reject<ArgumentException>(() => audit.Add(1, new double[4]));
        Reject<ArgumentException>(() => audit.Add(0, new double[3]));
        foreach (double bad in new[] { -.01, 1.01, double.NaN, double.PositiveInfinity })
        {
            Reject<ArgumentException>(() => new PlaneAudit([0, 0, 0, bad], fit));
            Reject<ArgumentException>(() => audit.Add(0, [0, 0, 0, bad]));
        }
        audit.Add(0, new double[4]);
        Reject<ArgumentException>(() => audit.Add(0, new double[4]));
        audit.Add(1, new double[4]);
        Reject<ArgumentException>(() => audit.Add(2, new double[4]));
        Require(audit.Finish().OracleMse == 0, "Rejected planes changed replay state.");
    }
}
