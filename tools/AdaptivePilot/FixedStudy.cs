using System.Security.Cryptography;

namespace AdaptivePilot;

struct Tally
{
    public int A, B, Unknown;
    public void Add(Choice result)
    {
        switch (result)
        {
            case Choice.A: A++; break;
            case Choice.B: B++; break;
            case Choice.Unknown: Unknown++; break;
            default: throw new ArgumentOutOfRangeException(nameof(result));
        }
    }

    public override readonly string ToString() => $"{A},{B},{Unknown}";
}

static class FixedStudy
{
    public const int Sessions = 4096;
    public static void Run(string output)
    {
        using var summary = File.CreateText(Path.Combine(output, "fixed.csv"));
        using var raw = new BinaryWriter(File.Create(Path.Combine(output, "fixed.bin")));
        summary.WriteLine("cell,order,estimator,schedule,a,b,unknown");
        for (int id = 0; id < Scene.Count; id++)
        {
            Scene scene = Scene.FromId(id);
            Instrument instrument = new("fixed", scene);
            Tally[,] counts = new Tally[4,4];
            for (int session = 0; session < Sessions; session++)
            {
                instrument.Start(session);
                WriteInputs(raw, instrument);
                for (int i = 0; i < 4; i++)
                {
                    var split = i == 3 ? instrument.Initial.HigherBackground : (Split)i;
                    Readings r = instrument.Allocate(split);
                    if (r.Live + 20 != 3600) throw new InvalidDataException("Elapsed time");
                    for (int j = 0; j < 4; j++)
                    {
                        Choice result = Compare(r, scene, (Estimator)j);
                        counts[i,j].Add(result);
                        raw.Write((byte)result);
                    }
                }
            }
            for (int i = 0; i < 4; i++)
            for (int j = 0; j < 4; j++)
            {
                string name = i == 3 ? "HigherBackground" : ((Split)i).ToString();
                summary.WriteLine($"{id},{scene.Order},{(Estimator)j},{name},{counts[i,j]}");
            }
        }
    }

    internal static void WriteInputs(BinaryWriter writer, Instrument instrument)
    {
        foreach (var e in instrument.PotentialReadings)
        {
            writer.Write(e.Plus);
            writer.Write(e.Minus);
        }
    }

    static Choice Compare(Readings r, Scene scene, Estimator estimator) => estimator switch
    {
        Estimator.Measured => Ranking.Decide(r),
        Estimator.Symmetric => Ranking.Decide(Ranking.Estimate(r.A, true), Ranking.Estimate(r.B, true)),
        Estimator.ExactFraction => Ranking.Decide(Ranking.Diagnostic(r.A.Science, scene.FractionA),
            Ranking.Diagnostic(r.B.Science, scene.FractionB)),
        Estimator.EqualFraction => Ranking.Decide(Ranking.Diagnostic(r.A.Science, .5),
            Ranking.Diagnostic(r.B.Science, .5)),
        _ => throw new ArgumentOutOfRangeException(nameof(estimator))
    };
}

static class Evidence
{
    public static void Run(string output, System.Action<string> run)
    {
        if (Directory.Exists(output) || File.Exists(output)) throw new ArgumentException("Use a fresh directory");
        Directory.CreateDirectory(output);
        run(output);
        var hashes = Directory.GetFiles(output).Order(StringComparer.Ordinal).Select(p =>
        {
            using var input = File.OpenRead(p);
            return $"{Convert.ToHexStringLower(SHA256.HashData(input))}  {Path.GetFileName(p)}";
        }).ToArray();
        File.WriteAllLines(Path.Combine(output, "SHA256SUMS"), hashes);
        foreach (var line in hashes) Console.WriteLine(line);
    }
}
