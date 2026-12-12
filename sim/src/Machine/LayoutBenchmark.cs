using System.Diagnostics;

namespace DFID.Sim.Machine;

public sealed record LayoutProtocol(string Schema, int[] Training, int[] Holdout, int Seed, int Warmup,
    int Repetitions, int MinimumBatchVoxels, double MaxMedianAbsolutePercentageError);

public sealed record LayoutMeasurement(int Side, int Batch, Samples Wall, long ImageSum)
{
    public double NsPerVoxel => Wall.Median / (Side * Side * Side);
}

public sealed record LayoutPrediction(LayoutMeasurement Run, double InterpolatedNs, double BaselineNs,
    double MedianAbsolutePercentageError, double BaselineError);

public sealed record LayoutScreen(string Order, string Layout, LayoutMeasurement[] Training,
    LayoutPrediction[] Holdout, bool Reversed, bool Passed);

public static class LayoutBenchmark
{
    private sealed class Scene
    {
        private readonly int side;
        private readonly int[] compact, records, expected, image;
        public Scene(int n, int seed)
        {
            side = n;
            int pixels = n * n;
            compact = new int[n * pixels];
            records = new int[4 * compact.Length];
            expected = new int[pixels];
            image = new int[pixels];
            var random = new Random(seed);
            Array.Fill(records, -1);
            for (int i = 0; i < compact.Length; i++)
            {
                int value = random.Next(1, 10);
                compact[i] = records[4 * i] = value;
                expected[i % pixels] += value;
            }
        }

        public void Project(ProjectionLayout layout) =>
            layout.Project(side, new CpuBuffer(layout.Words == 1 ? compact : records, image));

        public void Poison() => Array.Fill(image, -1);

        public void Check()
        {
            if (!image.AsSpan().SequenceEqual(expected))
                throw new InvalidOperationException("CPU projection differs from dense scalar oracle.");
        }
        public long ImageSum => expected.Sum();
    }

    public static long Verify(int side, int seed)
    {
        MemoryMatrix.ValidateSide(side);
        var scene = new Scene(side, seed);
        foreach (var layout in ProjectionLayout.All)
        {
            scene.Poison();
            scene.Project(layout);
            scene.Check();
        }
        return scene.ImageSum;
    }

    private static Dictionary<ProjectionLayout, LayoutMeasurement> Measure(int n, LayoutProtocol protocol)
    {
        var scene = new Scene(n, protocol.Seed);
        int voxels = n * n * n;
        int batch = (protocol.MinimumBatchVoxels + voxels - 1) / voxels;
        var random = new Random(protocol.Seed + n);
        var order = ProjectionLayout.All.ToArray();
        var times = order.ToDictionary(x => x, _ => new double[protocol.Repetitions]);
        foreach (var l in order)
        {
            for (int i = 0; i < protocol.Warmup; i++) scene.Project(l);
            scene.Check();
        }
        for (int i = 0; i < protocol.Repetitions; i++)
        {
            random.Shuffle(order);
            foreach (var layout in order)
            {
                scene.Poison();
                long t = Stopwatch.GetTimestamp();
                for (int j = 0; j < batch; j++) scene.Project(layout);
                long elapsed = Stopwatch.GetTimestamp() - t;
                if (elapsed <= 0) throw new InvalidOperationException("Insufficient timer resolution.");
                scene.Check();
                times[layout][i] = elapsed * 1e9 / Stopwatch.Frequency / batch;
            }
        }
        return times.ToDictionary(kv => kv.Key, kv => new LayoutMeasurement(n, batch, Samples.From(kv.Value), scene.ImageSum));
    }

    public static LayoutScreen[] Run(LayoutProtocol p)
    {
        if (p is not { Schema: "dfid-memory-study/1", Training: [16,20,24,32,64,80,112,124,128],
            Holdout: [40,72,104], Seed: 37201, Warmup: 12, Repetitions: 41, MinimumBatchVoxels: 65536,
            MaxMedianAbsolutePercentageError: 20 })
            throw new ArgumentException("Expected frozen A1 protocol v1.");

        var train = p.Training.Select(n => Measure(n, p)).ToArray();
        var fits = ProjectionLayout.All.ToDictionary(l => l, l => train.Select(x => x[l]).ToArray());
        var holdout = p.Holdout.Select(n => Measure(n, p)).ToArray();
        return ProjectionLayout.All.Select(l =>
        {
            var training = fits[l];
            var rows = holdout.Select(x => Predict(training, x[l])).ToArray();
            bool reversed = rows.Any(a => rows.Any(b =>
                a.Run.Wall.P90 < b.Run.Wall.P10 && a.InterpolatedNs > b.InterpolatedNs));
            return new LayoutScreen(l.Order, l.Layout, training, rows, reversed,
                !reversed && rows.All(r => r.MedianAbsolutePercentageError <= p.MaxMedianAbsolutePercentageError));
        }).ToArray();
    }

    private static LayoutPrediction Predict(LayoutMeasurement[] fit, LayoutMeasurement measured)
    {
        int n = measured.Side;
        var low = fit.Last(x => x.Side < n);
        var high = fit.First(x => x.Side > n);
        double fraction = (double)(n - low.Side) / (high.Side - low.Side);
        double predicted = (low.NsPerVoxel + fraction * (high.NsPerVoxel - low.NsPerVoxel)) * n * n * n;
        double baseline = Samples.From(fit.Select(t => t.NsPerVoxel).ToArray()).Median * n * n * n;
        double Error(double value) => Samples.From(measured.Wall.Ns
            .Select(t => 100 * Math.Abs(value - t) / t).ToArray()).Median;
        return new(measured, predicted, baseline, Error(predicted), Error(baseline));
    }
}
