namespace AdaptivePilot;

static class Checks
{
    static void Require(bool ok, string description)
    {
        if (!ok) throw new InvalidDataException(description);
    }

    public static void Run()
    {
        var zero = new PathData(new(100, 100, 5), new(200, 200, 10));
        Require(!Ranking.Estimate(zero).Valid && !Ranking.Estimate(default).Valid, "missing source");
        Require(Ranking.Decide(new Readings(zero, zero, Readout.FoldedBands)) == Choice.Unknown, "empty comparison");
        Require(!Ranking.Diagnostic(new(99, 1, 1), .25).Valid, "invalid response");
        var a = new Response(.1, .0001);
        var b = new Response(.3, .0001);
        Require(Ranking.Decide(a, a) == Choice.Unknown && Ranking.Decide(a, b) == Choice.A &&
            Ranking.Decide(b, a) == Choice.B, "rank order");
        var tie = new Blanks(new(10, 10, 1), new(20, 20, 2));
        Require(tie.HigherBackground == Split.Equal, "ties use rates");
        var test = new Instrument("check", Scene.FromId(0));
        test.Start(0);
        var initial = test.FirstPair;
        foreach (Action i in Enum.GetValues<Action>())
        foreach (Action j in Enum.GetValues<Action>())
        {
            var next = test.Extend(test.Extend(initial, i), j);
            var reversed = test.Extend(test.Extend(initial, j), i);
            Require(next == reversed && next.Live + 30 == 3600, "stationary prefixes");
            Require(RejectsExtraExposure(test, next), "over budget");
        }
        foreach (Split split in Enum.GetValues<Split>())
            Require(test.Allocate(split).Live + 20 == 3600, "fixed budget");
        test.Start(1);
        Require(initial != test.FirstPair, "distinct sessions");
        test.Start(0);
        Require(initial == test.FirstPair, "replay");
        var other = new Instrument("independent", Scene.FromId(0));
        other.Start(0);
        Require(initial != other.FirstPair, "distinct namespaces");
        var strong = new Readings(new(new(10000, 10000, 1), new(10, 10, 1)),
            new(new(15000, 5000, 1), new(10, 10, 1)), Readout.FoldedBands);
        Require(Ranking.Decide(strong) == Choice.A &&
            Ranking.Decide(strong with { Readout = Readout.AmbiguousLeftRight }) == Choice.Unknown &&
            Ranking.Decide(strong with { Readout = Readout.Unspecified }) == Choice.Unknown, "readout guard");
        var table = new Values("probe", Decisions.States, 4);
        Require(table.Next(initial, null) == Decisions.ReduceVariance(initial), "unseen state");
        table.Observe(0, 3, 1);
        table.Observe(0, 2, 1);
        Require(table.Best(0) == 2, "tie order");
        table.Observe(0, 2, -4);
        Require(table.Best(0) == 3 && table.Best(1) == -1, "state isolation");
        var pairs = new Values("pairs", 12, 16);
        pairs.Observe(11, 0, 1);
        pairs.Observe(11, 5, -4);
        pairs.Observe(11, 6, 0);
        Require(pairs.Best(11) == 0 && pairs.Best(11, 4, 4) == 2, "locked last action");
        Require(Training.Reward(Choice.B, Choice.Unknown) == -4 &&
                Training.Reward(Choice.B, Choice.A) == -4 &&
                Training.Reward(Choice.Unknown, Choice.A) == 0 &&
                Training.Reward(Choice.Unknown, Choice.Unknown) == 0 &&
                Training.Reward(Choice.A, Choice.A) == 1, "reward");
        Require(Decisions.Context(new(new(25, 50, 1), new(10, 15, 1))) == 1 &&
            Decisions.Context(tie) == 0, "rate group");
        for (int group = 0; group < 3; group++)
        {
            int pair = Decisions.RatePair(group);
            Require(pair / 4 == new[] {0, 2, 3}[group] && pair % 4 == new[] {1, 0, 1}[group], "pair rule");
        }
        foreach (var (center, expected) in new[] { (0d, .5), (.05, .4978739820480381),
            (.1, .4957417359057865), (.15, .4935970544947914) })
            Require(Math.Abs(TransferStudy.Positive(center) - expected) < 1e-14 &&
                Math.Abs(TransferStudy.Positive(-center) - (1-expected)) < 1e-14, "integrated bands");
        var reference = Resources.Scenario(0);
        Require(reference.Normalize(initial) == initial, "nominal rates");
        for (int i = 0; i < 18; i++)
        {
            var resource = Resources.Scenario(i);
            var shot = resource.Normalize(initial);
            double clock = 2 * shot.A.Blank.Seconds / resource.Blank +
                4 * shot.A.Science.Seconds / resource.Science + 6*5;
            Require(Math.Abs(clock - 60 * resource.Minutes) < 1e-8, "budget calibration");
            for (int id = 9; id < 27; id++)
            {
                var scene = Scene.FromId(id);
                var (x, y) = resource.Background(scene);
                Require(Math.Abs(x + y - 1) < 1e-12 && (resource.Drift == 0 ? x == scene.BlankA :
                    (x - scene.BlankA) * resource.Drift < 0), "background transfer");
            }
        }
        Console.WriteLine("PASS costs, prefixes, order, isolation, state fallback, rewards, ties and resources");
    }

    static bool RejectsExtraExposure(Instrument test, Readings full)
    {
        try { test.Extend(full, Action.BlankA); }
        catch (ArgumentException) { return true; }
        return false;
    }
}
