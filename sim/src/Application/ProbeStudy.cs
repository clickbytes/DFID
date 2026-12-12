using DFID.Sim.Core;

namespace DFID.Sim.Application;

public sealed record StudySplit(int First, int Count, int NoiseSeed, int ShuffleSeed, int BootstrapSeed);
public sealed record StudyDesign(string Schema, int[] Sides, double[] NoiseSd, double PrimarySd,
    StudySplit Development, StudySplit Holdout, int Resamples, double TargetHalfWidth);
public sealed record ProbeTrial(int Seed, int Side, double Sd, string Truth, string Method,
    double? Probe, ProbabilityEstimate Estimate, ProbeScore Score);

public sealed class ProbeStudy(Observe observe, Func<Observation, double, NoisyObservation> measure)
{
    private sealed record TrialInput(int Seed, string Truth, NoisyObservation Measurement);

    public ProbeTrial[] Run(StudyDesign design, StudySplit split)
    {
        var shuffle = new Random(split.ShuffleSeed);
        var trials = new List<ProbeTrial>();
        foreach (int side in design.Sides)
        {
            var cells = design.NoiseSd.ToDictionary(sd => sd, _ => new List<TrialInput>());
            foreach (int seed in Enumerable.Range(split.First, split.Count))
            {
                var near = observe.Run(side, seed, "near", true).Data;
                var far = observe.Run(side, seed, "far", true).Data;
                if (!near.Columns.SequenceEqual(far.Columns))
                    throw new InvalidOperationException("Identical projection control failed.");
                foreach (var sd in design.NoiseSd)
                {
                    cells[sd].Add(new(seed, "near", measure(near, sd)));
                    cells[sd].Add(new(seed, "far", measure(far, sd)));
                }
            }

            foreach (double sd in design.NoiseSd)
            {
                var samples = cells[sd];
                var permutation = samples.Select(t => t.Measurement.Probe).ToArray();
                shuffle.Shuffle(permutation);
                for (int i = 0; i < samples.Count; i++)
                {
                    var sample = samples[i];
                    var input = sample.Measurement;
                    Add("image", input with { Probe = null, Variance = null });
                    Add("probe", input);
                    Add("shuffled", input with { Probe = permutation[i] });

                    void Add(string method, NoisyObservation data)
                    {
                        var estimate = ProbeInference.Run(data);
                        trials.Add(new(sample.Seed, side, sd, sample.Truth, method, data.Probe,
                            estimate, ProbeEvaluation.Run(sample.Truth, estimate)));
                    }
                }
            }
        }
        return trials.ToArray();
    }
}
