namespace AdaptivePilot;

static class TransferStudy
{
    const int Sessions = 16384;
    static readonly double[] Residuals = [0, .0025, -.0025, .005, -.005, .01, -.01, .02, -.02, .05, -.05];

    // Integrate exp(-t²/2) term by term from 0 to z. Only needed near zero.
    static double Normal(double z)
    {
        if (Math.Abs(z) > 1.08) throw new ArgumentOutOfRangeException(nameof(z));
        double term = z, sum = z;
        for (int k = 1; k <= 18; k++)
        {
            term *= -z * z / (2 * k);
            sum += term / (2 * k + 1);
        }
        return .5 + sum / Math.Sqrt(2 * Math.PI);
    }

    internal static double Positive(double x) =>
        Normal((-2-x)/2) + Normal((2-x)/2) - Normal(-x/2);

    public static void Run(string root)
    {
        using var summary = File.CreateText(Path.Combine(root, "transfer.csv"));
        using var raw = new BinaryWriter(File.Create(Path.Combine(root, "transfer.bin")));
        summary.WriteLine("phase,minutes,residual,cell,a,b,unknown");
        for (int phase = 0; phase < 2 * Residuals.Length; phase++)
        {
            int minutes = phase < Residuals.Length ? 90 : 105;
            double offset = Residuals[phase % Residuals.Length];
            var resources = new Resources(minutes, 1, 1, 0);
            for (int id = 9; id < 27; id++)
            {
                var scene = Scene.FromId(id);
                double x = (id / 3 % 3) switch { 0 => 0, 1 => .1, _ => -.1 };
                double plus = Positive(x + offset);
                Instrument sensor = new($"transfer{phase}", scene, resources.ClockScale,
                    resources.ClockScale, plus, 1 - plus);
                var scores = new Tally();
                for (int session = 0; session < Sessions; session++)
                {
                    sensor.Start(session);
                    FixedStudy.WriteInputs(raw, sensor);
                    var start = sensor.FirstPair;
                    var r = resources.Normalize(start);
                    int pair = Decisions.RatePair(Decisions.Context(new(r.A.Blank, r.B.Blank)));
                    var next = sensor.Extend(start, (Action)(pair/4));
                    var final = resources.Normalize(sensor.Extend(next, (Action)(pair%4)));
                    if (Math.Abs(final.Live + 30 - 60 * minutes) > 1e-8)
                        throw new InvalidDataException("Elapsed time");
                    Choice result = Ranking.Decide(final);
                    scores.Add(result);
                    raw.Write((byte)pair);
                    raw.Write((byte)result);
                }
                summary.WriteLine($"{phase},{minutes},{offset},{id},{scores}");
            }
        }
    }
}
