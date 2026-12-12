namespace DFID.Sim.Application;

// The held-out evaluator is the only layer in the study that takes truth and estimates together.
public sealed record IntervalScore(int Count, int Hits, double ScoreSum)
{
    public double? Coverage => Count == 0 ? null : (double)Hits / Count;
    public double? MeanScore => Count == 0 ? null : ScoreSum / Count;

    public static IntervalScore Pool(IEnumerable<IntervalScore> scores) =>
        scores.Aggregate(new IntervalScore(0, 0, 0), (a, b) =>
            new(checked(a.Count + b.Count), checked(a.Hits + b.Hits), a.ScoreSum + b.ScoreSum));

    internal bool Valid => Count >= 0 && Hits >= 0 && Hits <= Count && ScoreSum >= 0 && ScoreSum <= 40.0 * Count;
}

public sealed record DepthScore(double VoxelRmse, IntervalScore Low, IntervalScore Other)
{
    internal bool Valid(int count) => VoxelRmse is >= 0 and <= 1 &&
        Low.Valid && Other.Valid && (long)Low.Count + Other.Count == count;

    private sealed class Bucket
    {
        private int count, hits;
        private double score;
        internal void Add(double target, double lo, double hi)
        {
            count++;
            if (lo <= target && target <= hi) hits++;
            score += hi - lo + 40 * Math.Max(0, Math.Max(lo - target, target - hi));
        }

        internal IntervalScore Result() => new(count, hits, score);
    }

    public static DepthScore Evaluate(int side, int slabs, double[] truth, VolumeEstimate estimate)
    {
        if (side is < 1 or > 256 || slabs is not (1 or 4) || side % slabs != 0 ||
            truth.Length != side * side * side || estimate.Mean.Length != side * side * slabs ||
            estimate.Lower95.Length != estimate.Mean.Length || estimate.Upper95.Length != estimate.Mean.Length)
            throw new ArgumentException("Expected aligned truth and complete depth estimates.");
        int area = side * side, thickness = side / slabs;
        var low = new Bucket();
        var other = new Bucket();
        double squared = 0;
        for (int j = 0; j < estimate.Mean.Length; j++)
        {
            if (estimate.Mean[j] is not double m || m is not (>= 0 and <= 1) ||
                estimate.Lower95[j] is not double lo || estimate.Upper95[j] is not double hi ||
                !(0 <= lo && lo <= hi && hi <= 1))
                throw new ArgumentException("Invalid bounded mean or interval on complete support.");
            int start = j / area * thickness * area + j % area;
            double sum = 0;
            for (int z = 0; z < thickness; z++)
            {
                double d = truth[start + z * area];
                if (d is not (>= 0 and <= 1)) throw new ArgumentException("Invalid density.");
                sum += d;
                squared += (d - m) * (d - m);
            }
            double target = sum / thickness;
            (target < .01 ? low : other).Add(target, lo, hi);
        }
        return new(Math.Sqrt(squared / truth.Length), low.Result(), other.Result());
    }
}
