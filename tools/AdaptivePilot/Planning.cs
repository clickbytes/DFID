namespace AdaptivePilot;

sealed class Planning
{
    readonly Values final = new("Final", 48, 4);
    readonly Values lookahead = new("Lookahead", 12, 4);
    readonly Values immediate = new("Immediate", 12, 4);
    readonly Values pairs = new("OpenLoop", 12, 16);
    const string Header = "method,state,action,visits,reward";
    IEnumerable<Values> Tables => [final, lookahead, immediate, pairs];

    public Action Start(Readings initial, bool shortHorizon = false)
    {
        int row = Decisions.State(initial, null);
        return (Action)(shortHorizon ? immediate : lookahead).Best(row);
    }

    public Action Finish(Readings next, Action previous) =>
        (Action)final.Best(Decisions.State(next, previous) - 12);

    public Action Lock(Readings initial, Action first) =>
        (Action)pairs.Best(Decisions.State(initial, null), 4*(int)first, 4);

    public int CommitPair(Readings initial) => pairs.Best(Decisions.State(initial, null));

    public const string Frozen = "8d4a2d95fc66f21ec393444cbe18dd4f7ff96270960a3e87284305f5d67a353c";

    public static Planning Load(string path)
    {
        using var input = File.OpenRead(path);
        if (Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(input)) != Frozen)
            throw new InvalidDataException("Planning digest mismatch");
        input.Position = 0;
        using var reader = new StreamReader(input);
        if (reader.ReadLine() != Header) throw new InvalidDataException("Invalid header");
        Planning planning = new();
        foreach (var table in planning.Tables)
        {
            table.Load(reader);
            table.RequireCoverage();
        }
        if (reader.ReadLine() != null) throw new InvalidDataException("Unexpected policy data");
        return planning;
    }

    public static void Train(string output)
    {
        var p = new Planning();
        for (int stage = 0; stage < 2; stage++)
        {
            for (int id = 0; id < Scene.Count; id++)
            {
                var scene = Scene.FromId(id);
                var sensor = new Instrument("fit0", scene);
                for (int t = stage * 4096; t < (stage + 1) * 4096; t++)
                {
                    sensor.Start(t);
                    p.Update(sensor, scene.Winner, stage == 0);
                }
            }
            if (stage == 0) p.final.RequireCoverage();
        }
        using var writer = File.CreateText(Path.Combine(output, "planning.csv"));
        writer.WriteLine(Header);
        foreach (var table in p.Tables)
        {
            table.RequireCoverage();
            table.Save(writer);
        }
    }

    void Update(Instrument sensor, Choice winner, bool fitLast)
    {
        Readings initial = sensor.FirstPair;
        int root = Decisions.State(initial, null);
        for (int i = 0; i < 4; i++)
        {
            var next = sensor.Extend(initial, (Action)i);
            int child = Decisions.State(next, (Action)i) - 12;
            if (!fitLast)
                immediate.Observe(root, i, Training.Reward(Ranking.Decide(next), winner));
            for (int j = 0; j < 4; j++)
            {
                var end = sensor.Extend(next, (Action)j);
                int score = Training.Reward(Ranking.Decide(end), winner);
                if (fitLast)
                {
                    final.Observe(child, j, score);
                }
                else
                {
                    pairs.Observe(root, 4*i+j, score);
                    if (j == final.Best(child)) lookahead.Observe(root, i, score);
                }
            }
        }
    }
}
