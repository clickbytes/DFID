namespace AdaptivePilot;

readonly record struct Resources(int Minutes, double Science, double Blank, int Drift)
{
    public double ClockScale => (Minutes * 60 - 30) / 3570d;
    public double ScienceScale => Science * ClockScale;
    public double BlankScale => Blank * ClockScale;

    public static Resources Scenario(int phase) => phase switch
    {
        >= 0 and <= 9 => new(60 + phase * 5, 1, 1, 0),
        10 or 11 or 12 => new(60, Factor(phase - 10), 1, 0),
        13 or 14 or 15 => new(60, 1, Factor(phase - 13), 0),
        16 or 17 => new(90, 1, 1, phase == 16 ? 1 : -1),
        _ => throw new ArgumentOutOfRangeException(nameof(phase))
    };

    static double Factor(int index) => index switch { 0 => 1.5, 1 => 2, _ => 3 };

    // Background probability in the two folded positive bands during science.
    public (double A, double B) Background(Scene scene)
    {
        if (Drift == 0) return (scene.BlankA, scene.BlankB);
        int nominal = (scene.Id / 3 % 3) switch { 0 => 0, 1 => 2, _ => -2 };
        double a = (nominal + Drift) switch
        {
            -3 => .5064029455052086,
            -1 => .5021260179519619,
            1 => .4978739820480381,
            3 => .4935970544947914,
            _ => throw new InvalidDataException("Unknown offset")
        };
        return (a, 1 - a);
    }

    // Only the known exposure conversion travels to the estimator.
    PathData Normalize(PathData d) => new(
        d.Science with { Seconds = d.Science.Seconds * ScienceScale },
        d.Blank with { Seconds = d.Blank.Seconds * BlankScale });

    public Readings Normalize(Readings r) => new(Normalize(r.A), Normalize(r.B), r.Readout);
}

static class BudgetStudy
{
    static readonly string[] Names = ["RatePair", "Myopic", "MonteCarlo", "Lookahead"];

    public static void Run(string original, string fitted, string fresh)
    {
        Policies policies = Policies.Load(original, Comparison.FrozenPolicy);
        Planning planning = Planning.Load(fitted);
        Evidence.Run(fresh, root => Evaluate(root, planning, policies));
    }

    static void Evaluate(string root, Planning planning, Policies p)
    {
        using var summary = File.CreateText(Path.Combine(root, "budget.csv"));
        using var raw = new BinaryWriter(File.Create(Path.Combine(root, "budget.bin")));
        File.WriteAllLines(Path.Combine(root, "inputs.sha256"),
            [$"{Comparison.FrozenPolicy}  policy.csv", $"{Planning.Frozen}  planning.csv"]);
        summary.WriteLine("phase,minutes,science,blank,drift,cell,policy,a,b,unknown");
        for (int phase = 0; phase < 18; phase++)
        {
            Resources resources = Resources.Scenario(phase);
            for (int id = 9; id < 27; id++)
            {
                var scene = Scene.FromId(id);
                var (a, b) = resources.Background(scene);
                Instrument sensor = new($"budget{phase}", scene, resources.ScienceScale, resources.BlankScale, a, b);
                Tally[] scores = new Tally[Names.Length];
                for (int session = 0; session < 16384; session++)
                {
                    sensor.Start(session);
                    FixedStudy.WriteInputs(raw, sensor);
                    var start = sensor.FirstPair;
                    var r = resources.Normalize(start);
                    int pair = Decisions.RatePair(Decisions.Context(new(r.A.Blank, r.B.Blank)));
                    Choose(0, (Action)(pair/4), null, (Action)(pair%4));
                    Choose(1, p.Myopic.Next(r, null), p.Myopic, null);
                    Choose(2, p.MonteCarlo[0].Next(r, null), p.MonteCarlo[0], null);
                    Choose(3, planning.Start(r), null, null);

                    void Choose(int index, Action first, Values? table, Action? locked)
                    {
                        Readings next = sensor.Extend(start, first);
                        Readings observed = resources.Normalize(next);
                        Action second = locked ?? table?.Next(observed, first) ?? planning.Finish(observed, first);
                        Readings final = sensor.Extend(next, second);
                        double elapsed = final.Live * resources.ClockScale + 30;
                        if (Math.Abs(elapsed - 60 * resources.Minutes) > 1e-8)
                            throw new InvalidDataException("Elapsed time");
                        Choice result = Ranking.Decide(resources.Normalize(final));
                        scores[index].Add(result);
                        raw.Write((byte)(4*(int)first + (int)second));
                        raw.Write((byte)result);
                    }
                }
                for (int i = 0; i < Names.Length; i++)
                    summary.WriteLine($"{phase},{resources.Minutes},{resources.Science},{resources.Blank}," +
                        $"{resources.Drift},{id},{Names[i]},{scores[i]}");
            }
        }
    }
}
