namespace AdaptivePilot;

enum Order { NearA, NearB, Tie }

// P(outer left or inner right) for the stated Gaussian profiles.
// The independent Python audit integrates all four channel masses.
readonly record struct Scene(int Id, double FractionA, double FractionB,
    double BlankA, double BlankB, Order Order)
{
    public const int Count = 27;
    const double LowPlus = .5223841360560195, LowMinus = .5231715368754433;
    const double HighMinus = .5459493733411747;
    public double SourceA => Order == Order.NearB ? HighMinus : LowPlus;
    public double SourceB => Order == Order.NearA ? HighMinus :
        Order == Order.NearB ? LowPlus : LowMinus;
    public Choice Winner => Order switch
    {
        Order.NearA => Choice.A, Order.NearB => Choice.B, _ => Choice.Unknown
    };

    public static Scene FromId(int id, bool broad = false)
    {
        if (id < 0 || id >= Count) throw new ArgumentOutOfRangeException(nameof(id));
        double fraction = (id / 9) switch { 0 => .5, 1 => .75, _ => .25 };
        double offset = broad ? .0079987289993131 : .0042582640942135;
        double shift = (id / 3 % 3) switch { 0 => 0, 1 => -offset, _ => offset };
        return new(id, fraction, 1 - fraction, .5 + shift, .5 - shift, (Order)(id % 3));
    }
}

// The simulator holds the complete potential exposures. A policy receives
// only Blanks or Readings. Different schedules share the same prefixes.
sealed class Instrument
{
    static readonly double[] Intervals = [624, 2.5, 621.5, 5, 619, 7.5, 537, 624, 624];
    readonly Poisson[] quantiles = new Poisson[36];
    readonly Draws stream;
    readonly Readout readout = Readout.FoldedBands;
    readonly Exposure[] cumulative = new Exposure[18];

    public Instrument(string phase, Scene scene) : this(phase, scene, 1, 1, scene.BlankA, scene.BlankB) { }

    public Instrument(string phase, Scene scene, double scienceScale, double blankScale,
        double scienceBackgroundA, double scienceBackgroundB)
    {
        stream = new Draws($"dfid-schedule/1|{phase}|{scene.Id}");
        SetPath(0, scene.FractionA, scene.SourceA, scene.BlankA, scienceScale, blankScale, scienceBackgroundA);
        SetPath(9, scene.FractionB, scene.SourceB, scene.BlankB, scienceScale, blankScale, scienceBackgroundB);
    }

    // Dedicated branch for the F059 ambiguity check. It has no scene labels.
    private Instrument(string phase, double sourceRight)
    {
        readout = Readout.AmbiguousLeftRight;
        stream = new Draws($"dfid-schedule/1|{phase}|0");
        SetPath(0, .5, sourceRight, .5);
        SetPath(9, .5, sourceRight, .5);
    }

    public static Instrument Ambiguous() => new("ambiguous", 2 * (.5319134937672008 - .25));

    void SetPath(int path, double f, double signal, double background,
        double scienceScale = 1, double blankScale = 1, double? scienceBackground = null)
    {
        for (int i = 0; i < Intervals.Length; i++)
        {
            double sourceRate = i < 6 ? 100 * f : 0;
            double blankRate = 100 * (1 - f);
            double effective = Intervals[i] * (i < 6 ? scienceScale : blankScale);
            double bg = i < 6 ? scienceBackground ?? background : background;
            double plus = sourceRate * signal + blankRate * bg;
            quantiles[(path + i) * 2] = new(effective * plus);
            quantiles[(path + i) * 2 + 1] = new(effective * (sourceRate + blankRate - plus));
        }
    }

    public void Start(long session)
    {
        Span<double> u = stackalloc double[36];
        stream.Fill(session, u);
        for (int i = 0; i < cumulative.Length; i++)
        {
            int j = i % 9;
            Exposure e = new(quantiles[2*i].Sample(u[2*i]),
                quantiles[2*i+1].Sample(u[2*i+1]), Intervals[j]);
            cumulative[i] = j == 0 || j == 6 ? e : cumulative[i-1] + e;
        }
    }

    public ReadOnlySpan<Exposure> PotentialReadings => cumulative;
    public Blanks Initial => new(cumulative[6], cumulative[15]);

    public Readings Allocate(Split split)
    {
        int i = split switch { Split.Equal => 3, Split.LongA => 5, Split.LongB => 1,
            _ => throw new ArgumentOutOfRangeException(nameof(split)) };
        return new(new(cumulative[i], Initial.A), new(cumulative[9 + 6 - i], Initial.B), readout);
    }

    public Readings FirstPair => new(new(cumulative[0], Initial.A), new(cumulative[9], Initial.B), readout);

    public Readings Extend(Readings r, Action action)
    {
        if (r.SlotsUsed is not (2 or 3)) throw new ArgumentException("Expected 2 or 3 slots");
        static int ScienceIndex(Exposure current) => current.Seconds == 624 ? 2 : 4;
        static int BlankIndex(Exposure current) => current.Seconds == 537 ? 7 : 8;
        if (r.Readout != readout) throw new InvalidDataException("Mismatched instrument");
        var (a, b, _) = r;
        Readings next = action switch
        {
            Action.ScienceA => new(new(cumulative[ScienceIndex(a.Science)], a.Blank), b, readout),
            Action.ScienceB => new(a, new(cumulative[9 + ScienceIndex(b.Science)], b.Blank), readout),
            Action.BlankA => new(new(a.Science, cumulative[BlankIndex(a.Blank)]), b, readout),
            Action.BlankB => new(a, new(b.Science, cumulative[9 + BlankIndex(b.Blank)]), readout),
            _ => throw new ArgumentOutOfRangeException(nameof(action))
        };
        if (next.Live != r.Live + 624) throw new InvalidDataException("Invalid exposure prefix");
        return next;
    }
}
