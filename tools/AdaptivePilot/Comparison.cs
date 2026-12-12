namespace AdaptivePilot;

// Schedule IDs 0..15 encode 4*first + second. IDs 16..18 encode a split.
// Score every policy on one immutable set of potential counts per session.
static class Comparison
{
    internal const string FrozenPolicy = "5b66e5fc5bc233b4b3168a630467e8b03434af6f2d7188583320b26f1d14c6e2";
    public static string[] Names(Policies policies) =>
    [
        "Equal", "LongA", "LongB", "HigherBackground", "RateSplit", policies.Split.Name,
        .. Enumerable.Range(0, 16).Select(i => $"Fixed{i / 4}{i % 4}"),
        "RatePair", policies.Pair.Name, "Variance", policies.Myopic.Name,
        .. policies.MonteCarlo.Select(t => t.Name)
    ];

    public static void Select(string policyPath, string output)
    {
        Policies policies = Policies.Load(policyPath, FrozenPolicy);
        Evidence.Run(output, root => Run(root, policies, "select", 4096));
    }

    public static void Assess(string policyPath, string output)
    {
        Policies policies = Policies.Load(policyPath, FrozenPolicy);
        Evidence.Run(output, root =>
        {
            AmbiguityControl.Run(root, policies.MonteCarlo[0]);
            Run(root, policies, "assess", 32768);
            Run(root, policies, "wide", 32768, true);
        });
    }

    static void Run(string root, Policies policies, string phase, int n, bool broad = false)
    {
        string[] names = Names(policies);
        using var summary = File.CreateText(Path.Combine(root, $"{phase}.csv"));
        using var raw = new BinaryWriter(File.Create(Path.Combine(root, $"{phase}.bin")));
        File.WriteAllText(Path.Combine(root, "policy.sha256"), FrozenPolicy + "\n");
        summary.WriteLine("cell,order,policy,a,b,unknown," +
            string.Join(',', Enumerable.Range(0, 19).Select(i => $"plan{i}")));
        for (int id = 0; id < Scene.Count; id++)
        {
            Scene scene = Scene.FromId(id, broad);
            Instrument sensor = new(phase, scene);
            Tally[] scores = new Tally[names.Length];
            int[][] plans = names.Select(_ => new int[19]).ToArray();
            for (int session = 0; session < n; session++)
            {
                sensor.Start(session);
                FixedStudy.WriteInputs(raw, sensor);
                int current = 0;
                void Record(int plan, Readings readings)
                {
                    if (readings.Live + (plan < 16 ? 30 : 20) != 3600)
                        throw new InvalidDataException("Elapsed time");
                    Choice answer = Ranking.Decide(readings);
                    scores[current].Add(answer);
                    plans[current++][plan]++;
                    raw.Write((byte)plan);
                    raw.Write((byte)answer);
                }

                void SplitPlan(Split split) => Record(16 + (int)split, sensor.Allocate(split));

                void PairPlan(int code)
                {
                    var r = sensor.Extend(sensor.FirstPair, (Action)(code / 4));
                    Record(code, sensor.Extend(r, (Action)(code % 4)));
                }

                void Feedback(Values? table)
                {
                    var r = sensor.FirstPair;
                    Action first = table?.Next(r, null) ?? Decisions.ReduceVariance(r);
                    var next = sensor.Extend(r, first);
                    Action second = table?.Next(next, first) ?? Decisions.ReduceVariance(next);
                    Record(4 * (int)first + (int)second, sensor.Extend(next, second));
                }

                int group = Decisions.Context(sensor.Initial);
                SplitPlan(Split.Equal);
                SplitPlan(Split.LongA);
                SplitPlan(Split.LongB);
                SplitPlan(sensor.Initial.HigherBackground);
                SplitPlan((Split)group);
                int split = policies.Split.Best(group);
                SplitPlan(split < 0 ? (Split)group : (Split)split);
                for (int pair = 0; pair < 16; pair++) PairPlan(pair);
                PairPlan(Decisions.RatePair(group));
                int learnedPair = policies.Pair.Best(group);
                PairPlan(learnedPair < 0 ? Decisions.RatePair(group) : learnedPair);
                Feedback(null);
                Feedback(policies.Myopic);
                foreach (var table in policies.MonteCarlo) Feedback(table);
                if (current != names.Length) throw new InvalidDataException("Missing policy");
            }
            for (int i = 0; i < names.Length; i++)
                summary.WriteLine($"{id},{scene.Order},{names[i]},{scores[i]},{string.Join(',', plans[i])}");
        }
    }
}
