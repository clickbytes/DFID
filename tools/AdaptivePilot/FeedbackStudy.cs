namespace AdaptivePilot;

static class FeedbackStudy
{
    static readonly string[] Names =
        ["Lookahead", "Locked", "Immediate", "OpenLoop", "RatePair", "ScienceOnly", "Myopic", "MonteCarlo"];
    static readonly double[] Fractions = [.5, .75, .25, .6, .4, .5625, .4375];

    internal const int Sessions = 32768;
    internal static ReadOnlySpan<string> Methods => Names;

    internal static Scene GetScene(int id)
    {
        if (id < 0 || id >= Fractions.Length * 9)
            throw new ArgumentOutOfRangeException(nameof(id), "Choose a feedback cell from 0 to 62");
        double f = Fractions[id / 9];
        return Scene.FromId(id % 9) with { Id = id, FractionA = f, FractionB = 1-f };
    }

    public static void Run(string original, string fitted, string fresh)
    {
        Policies policies = Policies.Load(original, Comparison.FrozenPolicy);
        Planning planning = Planning.Load(fitted);
        Evidence.Run(fresh, root => Evaluate(root, planning, policies));
    }

    static void Evaluate(string root, Planning planning, Policies policies)
    {
        using var summary = File.CreateText(Path.Combine(root, "feedback.csv"));
        using var raw = new BinaryWriter(File.Create(Path.Combine(root, "feedback.bin")));
        File.WriteAllLines(Path.Combine(root, "inputs.sha256"),
            [$"{Comparison.FrozenPolicy}  policy.csv", $"{Planning.Frozen}  planning.csv"]);
        summary.WriteLine("cell,order,policy,a,b,unknown,any_correct");
        for (int id = 0; id < Fractions.Length * 9; id++)
        {
            var scene = GetScene(id);
            var sensor = new Instrument("feedback", scene);
            Tally[] scores = new Tally[Names.Length];
            int any = 0;
            int[] plans = new int[Names.Length];
            Choice[] terminal = new Choice[19];
            for (int session = 0; session < Sessions; session++)
            {
                sensor.Start(session);
                FixedStudy.WriteInputs(raw, sensor);
                Choose(sensor, planning, policies, plans);
                AllOutcomes(sensor, terminal);
                for (int i = 0; i < plans.Length; i++)
                {
                    var decision = terminal[plans[i]];
                    raw.Write((byte)plans[i]);
                    raw.Write((byte)decision);
                    scores[i].Add(decision);
                }
                bool possible = scene.Winner != Choice.Unknown && terminal.Contains(scene.Winner);
                raw.Write(possible);
                if (possible) any++;
            }
            for (int i = 0; i < Names.Length; i++)
                summary.WriteLine($"{id},{scene.Order},{Names[i]},{scores[i]},{any}");
        }
    }

    internal static void Choose(Instrument sensor, Planning planner, Policies p, int[] plans)
    {
        Readings r = sensor.FirstPair;
        Action first = planner.Start(r);
        Action locked = planner.Lock(r, first);
        plans[1] = Encode(first, locked);
        plans[3] = planner.CommitPair(r);
        var group = Decisions.Context(sensor.Initial);
        plans[4] = Decisions.RatePair(group);
        plans[5] = group == 0 ? 1 : group == 1 ? 0 : 5;
        plans[0] = Encode(first, planner.Finish(sensor.Extend(r, first), first));
        Action immediate = planner.Start(r, true);
        plans[2] = Encode(immediate, planner.Finish(sensor.Extend(r, immediate), immediate));
        plans[6] = Feedback(p.Myopic);
        plans[7] = Feedback(p.MonteCarlo[0]);

        int Feedback(Values table)
        {
            Action a = table.Next(r, null);
            return Encode(a, table.Next(sensor.Extend(r, a), a));
        }
    }

    static int Encode(Action a, Action b) => 4 * (int)a + (int)b;

    // Evaluate the ceiling after all plans have been locked. No policy receives
    // these counterfactual answers. Equal counts imply equal terminal decisions.
    static void AllOutcomes(Instrument sensor, Choice[] terminal)
    {
        for (int i = 0; i < 4; i++)
        {
            Readings next = sensor.Extend(sensor.FirstPair, (Action)i);
            for (int j = 0; j < 4; j++)
            {
                Readings final = sensor.Extend(next, (Action)j);
                if (final.Live + 30 != 3600) throw new InvalidDataException("Elapsed time");
                terminal[4*i+j] = Ranking.Decide(final);
            }
        }
        for (int i = 0; i < 3; i++)
            terminal[16+i] = Ranking.Decide(sensor.Allocate((Split)i));
    }
}
