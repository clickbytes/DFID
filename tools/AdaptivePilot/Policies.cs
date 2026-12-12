namespace AdaptivePilot;

static class Decisions
{
    // One state for each previous action (plus the initial decision), rate
    // group and response difference bin. The transcript contains no scene ID.
    public const int States = 5 * 3 * 4;

    public static int Context(Blanks blank)
    {
        double diff = blank.A.Rate - blank.B.Rate;
        return diff > 12.5 ? 1 : diff < -12.5 ? 2 : 0;
    }

    public static int State(Readings r, Action? previous)
    {
        int stage = previous is Action action ? (int)action + 1 : 0;
        int group = Context(new(r.A.Blank, r.B.Blank));
        Response a = Ranking.Estimate(r.A), b = Ranking.Estimate(r.B);
        double sd = Math.Sqrt(a.Variance + b.Variance);
        double z = a.Valid && b.Valid && sd > 0 ? Math.Abs(a.Mean - b.Mean) / sd : 0;
        return (3 * stage + group) * 4 + (int)Math.Min(3, z);
    }

    public static int RatePair(int group) => group switch
    {
        0 => 1,   // science A then science B
        1 => 8,   // blank A then science A
        2 => 13,  // blank B then science B
        _ => throw new ArgumentOutOfRangeException(nameof(group))
    };

    static double Reduction(PathData path, bool blank)
    {
        var response = Ranking.Estimate(path);
        if (!response.Valid) return 0;
        Exposure e = blank ? path.Blank : path.Science;
        double rate = path.Science.Rate - path.Blank.Rate;
        double m = response.Mean;
        double v = (e.Plus * (1-m)*(1-m) + e.Minus * (1+m)*(1+m)) /
            (e.Seconds * e.Seconds * rate * rate);
        return v * 624 / (e.Seconds + 624);
    }

    public static Action ReduceVariance(Readings r)
    {
        Span<double> value = stackalloc double[] { Reduction(r.A, false), Reduction(r.B, false),
            Reduction(r.A, true), Reduction(r.B, true) };
        int best = 0;
        for (int i = 1; i < value.Length; i++)
            if (value[i] > value[best]) best = i;
        return (Action)best;
    }
}

sealed class Values(string name, int rows, int actions)
{
    readonly int[] visits = new int[rows * actions];
    readonly int[] reward = new int[rows * actions];
    public string Name => name;

    public void Observe(int row, int action, int score)
    {
        int i = row * actions + action;
        visits[i]++;
        reward[i] += score;
    }

    // Compare rational means directly. Low-index ties are reproducible.
    public int Best(int row) => Best(row, 0, actions);

    public int Best(int row, int offset, int count)
    {
        if (row < 0 || row >= rows || offset < 0 || count <= 0 || offset + count > actions)
            throw new ArgumentOutOfRangeException(nameof(row));
        int first = row * actions + offset, best = -1;
        for (int i = first; i < first + count; i++)
        {
            if (visits[i] == 0) continue;
            if (best < 0 || (long)reward[i]*visits[best] > (long)reward[best]*visits[i])
                best = i;
        }
        return best < 0 ? -1 : best - first;
    }

    public Action Next(Readings r, Action? previous)
    {
        int best = Best(Decisions.State(r, previous));
        return best < 0 ? Decisions.ReduceVariance(r) : (Action)best;
    }

    public void RequireCoverage()
    {
        if (visits.Any(v => v == 0)) throw new InvalidDataException($"Missing training data for {Name}");
    }

    public void Save(TextWriter file)
    {
        for (int i = 0; i < visits.Length; i++)
            file.WriteLine($"{name},{i/actions},{i%actions},{visits[i]},{reward[i]}");
    }

    public void Load(TextReader file)
    {
        for (int i = 0; i < visits.Length; i++)
        {
            string[] row = file.ReadLine()?.Split(',') ?? [];
            if (row.Length != 5 || row[0] != name || row[1] != (i/actions).ToString() ||
                row[2] != (i%actions).ToString() || !int.TryParse(row[3], out visits[i]) ||
                !int.TryParse(row[4], out reward[i]) || visits[i] < 0 ||
                visits[i] > Training.Episodes || reward[i] < -12L * visits[i] || reward[i] > visits[i])
                throw new InvalidDataException($"Invalid value in {name} row {i}");
        }
    }
}

sealed class Policies
{
    public readonly Values Split = new("LearnedSplit", 3, 3);
    public readonly Values Pair = new("LearnedPair", 3, 16);
    public readonly Values Myopic = new("Myopic", Decisions.States, 4);
    public readonly Values[] MonteCarlo = new[] { "MonteCarlo", "Penalty1", "Penalty12", "Repeat1", "Repeat2" }
        .Select(name => new Values(name, Decisions.States, 4)).ToArray();

    IEnumerable<Values> Tables => [Split, Pair, Myopic, .. MonteCarlo];
    const string Header = "method,state,action,visits,reward";

    public void Save(string path)
    {
        using var writer = File.CreateText(path);
        writer.WriteLine(Header);
        foreach (var table in Tables) table.Save(writer);
    }

    public static Policies Load(string path, string expectedHash)
    {
        using var input = File.OpenRead(path);
        if (Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(input)) != expectedHash)
            throw new InvalidDataException("Policy digest mismatch");
        input.Position = 0;
        using var reader = new StreamReader(input);
        if (reader.ReadLine() != Header) throw new InvalidDataException("Invalid header");
        Policies policies = new();
        foreach (var table in policies.Tables) table.Load(reader);
        if (reader.ReadLine() != null) throw new InvalidDataException("Unexpected policy data");
        return policies;
    }
}
