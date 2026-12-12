namespace AdaptivePilot;

// Read-only replay inside the published feedback grid. No training or new seeds.
static class FeedbackTrace
{
    public static void Print(int cell, int session)
    {
        var scene = FeedbackStudy.GetScene(cell);
        if (session < 0 || session >= FeedbackStudy.Sessions)
            throw new ArgumentOutOfRangeException(nameof(session), "Choose a session from 0 to 32767");
        var policy = Policies.Load("docs/evidence/adaptive-v1/policy.csv", Comparison.FrozenPolicy);
        var planner = Planning.Load("docs/evidence/feedback-v1/planning.csv");
        var sensor = new Instrument("feedback", scene);
        sensor.Start(session);
        var methods = FeedbackStudy.Methods;
        int[] plans = new int[methods.Length];
        FeedbackStudy.Choose(sensor, planner, policy, plans);

        var start = sensor.FirstPair;
        Console.WriteLine($"Synthetic feedback study / cell {cell} / session {session}");
        Console.WriteLine("Initial reads use 537 s per blank and 624 s per region. Each read costs another 5 s.");
        Console.WriteLine($"Blank rates (events/s)   A {start.A.Blank.Rate:F3}   B {start.B.Blank.Rate:F3}");
        Console.WriteLine($"Science rates (events/s) A {start.A.Science.Rate:F3}   B {start.B.Science.Rate:F3}");
        Console.WriteLine("Two choices of 624 s each remain. Locked commits both before seeing read 5.");
        Console.WriteLine("Method       Read 5     Read 6        Gap B-A    Margin   Result   Reward");
        for (int i = 0; i < methods.Length; i++)
        {
            Action first = (Action)(plans[i]/4), last = (Action)(plans[i]%4);
            var final = sensor.Extend(sensor.Extend(start, first), last);
            if (final.Live + 30 != 3600) throw new InvalidDataException("Elapsed time");
            Response a = Ranking.Estimate(final.A), b = Ranking.Estimate(final.B);
            Choice answer = Ranking.Decide(final);
            int reward = Training.Reward(answer, scene.Winner);
            Console.WriteLine($"{methods[i],-12} {first,-10} {last,-10} {b.Mean-a.Mean,10:F6} " +
                $"{Ranking.Threshold(a,b),9:F6}   {answer,-7} {reward,5}");
        }
        Console.WriteLine($"The true order for scoring was {scene.Order}. Each plan spent 3600 s.");
    }
}
