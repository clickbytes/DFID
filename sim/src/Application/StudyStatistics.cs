namespace DFID.Sim.Application;

public sealed record StudyCell(double Sd, string Method, int Trials, int SeedCount, double MeanBrier,
    double Coverage95, double AbstentionRate, double? ConditionalBrier, double MeanGain, double Lower95,
    double Upper95, double SeedVariance);

public static class StudyStatistics
{
    public static StudyCell[] Summarize(ProbeTrial[] trials, StudySplit split, int resamples)
    {
        return trials.GroupBy(t => (t.Sd, t.Method)).Select(cell =>
        {
            // Average both sheets and all sizes before drawing a seed. Subtract the fixed
            // image loss of 0.25 only at the end to retain variance for near-perfect signals.
            var losses = cell.GroupBy(t => t.Seed).OrderBy(g => g.Key)
                .Select(g => g.Average(t => t.Score.Brier)).ToArray();
            if (losses.Length != split.Count) throw new InvalidOperationException("Missing seed clusters.");
            var mean = losses.Average();
            var variance = losses.Sum(x => (x - mean) * (x - mean)) / (losses.Length - 1);
            // Restart each cell's stream to resample exactly the same clusters across methods and SDs.
            var random = new Random(split.BootstrapSeed);
            var sampled = new double[resamples];
            for (int b = 0; b < sampled.Length; b++)
            {
                for (int i = 0; i < losses.Length; i++)
                    sampled[b] += losses[random.Next(losses.Length)];
                sampled[b] /= losses.Length;
            }
            Array.Sort(sampled);
            double Percentile(double p)
            {
                double position = (sampled.Length - 1) * p;
                int index = (int)position;
                return sampled[index] + (sampled[index + 1] - sampled[index]) * (position - index);
            }

            return new StudyCell(cell.Key.Sd, cell.Key.Method, cell.Count(), losses.Length,
                cell.Average(t => t.Score.Brier), cell.Average(t => t.Score.Covered95 ? 1d : 0d),
                cell.Average(t => t.Score.Abstained ? 1d : 0d),
                cell.Where(t => !t.Score.Abstained).Average(t => (double?)t.Score.Brier),
                0.25 - mean, 0.25 - Percentile(0.975), 0.25 - Percentile(0.025), variance);
        }).ToArray();
    }
}
