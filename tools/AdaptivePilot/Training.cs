namespace AdaptivePilot;

static class Training
{
    const int Sessions = 8192;
    public const int Episodes = Sessions * Scene.Count;

    public static int Reward(Choice decision, Choice winner, int penalty = 4) =>
        decision == Choice.Unknown ? 0 : decision == winner ? 1 : -penalty;

    public static void Run(string output)
    {
        Policies policies = new();
        for (int replica = 0; replica < 3; replica++) Fit(output, policies, replica);
        policies.Save(Path.Combine(output, "policy.csv"));
    }

    static void Fit(string output, Policies policies, int replica)
    {
        var scenes = Enumerable.Range(0, Scene.Count).Select(id => Scene.FromId(id)).ToArray();
        var sensors = scenes.Select(scene => new Instrument($"fit{replica}", scene)).ToArray();
        var draws = scenes.Select(scene => new Draws($"dfid-schedule/1|fit{replica}-actions|{scene.Id}")).ToArray();
        Span<double> u = stackalloc double[4];
        using var record = new BinaryWriter(File.Create(Path.Combine(output, $"fit{replica}.bin")));
        for (int session = 0; session < Sessions; session++)
        {
            double explore = session < 1024 ? 1 : session < 4096 ? .4 : .1;
            foreach (var scene in scenes)
            {
                Instrument sensor = sensors[scene.Id];
                sensor.Start(session);
                FixedStudy.WriteInputs(record, sensor);
                draws[scene.Id].Fill(session, u);
                if (replica == 0)
                {
                    FitShortHorizon(policies, sensor, scene.Winner);
                    Episode(policies.MonteCarlo[0], sensor, scene.Winner, u, explore, 4, record);
                    Episode(policies.MonteCarlo[1], sensor, scene.Winner, u, explore, 1, record);
                    Episode(policies.MonteCarlo[2], sensor, scene.Winner, u, explore, 12, record);
                }
                else
                {
                    Episode(policies.MonteCarlo[replica+2], sensor, scene.Winner, u, explore, 4, record);
                }
            }
        }
        Console.WriteLine($"fit{replica} complete, {Episodes} sessions");
    }

    // Separate simulated copies supply immediate rewards for the baselines.
    // They never supply unrealised rewards to the two-step learner.
    static void FitShortHorizon(Policies p, Instrument sensor, Choice winner)
    {
        int group = Decisions.Context(sensor.Initial);
        for (int i = 0; i < 3; i++)
            p.Split.Observe(group, i, Reward(Ranking.Decide(sensor.Allocate((Split)i)), winner));
        Readings initial = sensor.FirstPair;
        int first = Decisions.State(initial, null);
        for (int i = 0; i < 4; i++)
        {
            var next = sensor.Extend(initial, (Action)i);
            p.Myopic.Observe(first, i, Reward(Ranking.Decide(next), winner));
            int second = Decisions.State(next, (Action)i);
            for (int j = 0; j < 4; j++)
            {
                var final = sensor.Extend(next, (Action)j);
                int score = Reward(Ranking.Decide(final), winner);
                p.Myopic.Observe(second, j, score);
                p.Pair.Observe(group, i * 4 + j, score);
            }
        }
    }

    static void Episode(Values table, Instrument sensor, Choice winner, ReadOnlySpan<double> u,
        double explore, int penalty, BinaryWriter record)
    {
        var initial = sensor.FirstPair;
        int row1 = Decisions.State(initial, null);
        Action a = u[0] < explore ? (Action)(int)(4*u[1]) : table.Next(initial, null);
        var next = sensor.Extend(initial, a);
        int row2 = Decisions.State(next, a);
        Action b = u[2] < explore ? (Action)(int)(4*u[3]) : table.Next(next, a);
        var decision = Ranking.Decide(sensor.Extend(next, b));
        int score = Reward(decision, winner, penalty);
        table.Observe(row1, (int)a, score);
        table.Observe(row2, (int)b, score);
        record.Write((byte)row1);
        record.Write((byte)a);
        record.Write((byte)row2);
        record.Write((byte)b);
        record.Write((byte)decision);
    }
}
