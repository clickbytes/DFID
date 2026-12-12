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
        Require(Ranking.Decide(new Readings(zero, zero)) == Choice.Unknown, "empty comparison");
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
        Console.WriteLine("PASS bounds, abstention, order, elapsed costs, prefixes and stream isolation");
    }

    static bool RejectsExtraExposure(Instrument test, Readings full)
    {
        try { test.Extend(full, Action.BlankA); }
        catch (ArgumentException) { return true; }
        return false;
    }
}
