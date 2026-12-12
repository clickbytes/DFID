namespace AdaptivePilot;

enum Action { ScienceA, ScienceB, BlankA, BlankB }
enum Split { Equal, LongA, LongB }
enum Choice { Unknown, A, B }
enum Readout { Unspecified, FoldedBands, AmbiguousLeftRight }
enum Estimator { Measured, Symmetric, ExactFraction, EqualFraction }

readonly record struct Exposure(int Plus, int Minus, double Seconds)
{
    public int Total => Plus + Minus;
    public double Rate => Total / Seconds;
    public double Signed => (Plus - Minus) / Seconds;
    public static Exposure operator +(Exposure x, Exposure y) =>
        new(x.Plus + y.Plus, x.Minus + y.Minus, x.Seconds + y.Seconds);
}

readonly record struct PathData(Exposure Science, Exposure Blank)
{
    public double Live => Science.Seconds + Blank.Seconds;
}

readonly record struct Blanks(Exposure A, Exposure B)
{
    public Split HigherBackground => A.Rate > B.Rate ? Split.LongA :
        B.Rate > A.Rate ? Split.LongB : Split.Equal;
}

readonly record struct Readings(PathData A, PathData B, Readout Readout)
{
    public double Live => A.Live + B.Live;
    public int SlotsUsed => checked((int)((Live - 1074) / 624));
}

readonly record struct Response(double Mean, double Variance)
{
    public bool Valid => Math.Abs(Mean) <= 1 && Variance >= 0 && double.IsFinite(Variance);
    public static Response Missing => new(double.NaN, double.NaN);
}

// A scoring procedure can see the recorded exposures. Only the diagnostic
// overload has a parameter for a known source fraction.
static class Ranking
{
    const double Width = .005637689664655;
    public static Choice Decide(Readings data) =>
        data.Readout == Readout.FoldedBands ? Decide(Estimate(data.A), Estimate(data.B)) : Choice.Unknown;

    public static double Threshold(Response a, Response b) => Width + 2.2 * Math.Sqrt(a.Variance + b.Variance);

    public static Choice Decide(Response a, Response b)
    {
        if (!a.Valid || !b.Valid) return Choice.Unknown;
        double threshold = Threshold(a, b);
        double difference = b.Mean - a.Mean;
        return difference > threshold ? Choice.A : difference < -threshold ? Choice.B : Choice.Unknown;
    }

    public static Response Estimate(PathData data, bool symmetric = false)
    {
        var (science, blank) = data;
        if (science.Seconds <= 0 || blank.Seconds <= 0) return Response.Missing;
        double rate = science.Rate - blank.Rate;
        if (rate <= 0) return Response.Missing;
        double m = (science.Signed - (symmetric ? 0 : blank.Signed)) / rate;
        double variance = Component(science, m) +
            (symmetric ? m * m * blank.Rate / blank.Seconds : Component(blank, m));
        return new(m, variance / (rate * rate));
    }

    public static Response Diagnostic(Exposure science, double fraction)
    {
        if (science.Total <= 0 || fraction <= 0) return Response.Missing;
        double d = science.Signed / science.Rate;
        return new(d / fraction, (1 - d * d) / (science.Total * fraction * fraction));
    }

    static double Component(Exposure e, double m) =>
        ((1 + m * m) * e.Rate - 2 * m * e.Signed) / e.Seconds;
}
