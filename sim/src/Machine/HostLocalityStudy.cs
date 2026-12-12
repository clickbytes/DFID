using System.Diagnostics;

namespace DFID.Sim.Machine;

public sealed record HostLocalityProtocol(string Schema, int[] Primary, int[] Diagnostics, int[] Slabs,
    string[] Labels, int BlockRows, int InputSeed, int OrderSeed, int Warmup, int Rounds,
    int BootstrapSeed, int Resamples, double MinimumReduction, double MaximumControlShift)
{
    internal void Validate()
    {
        if (this is not { Schema: "dfid-host-locality/1", Primary: [108,148,188,228],
            Diagnostics: [128,256], Slabs: [1,4], Labels: ["row","duplicate","plane","block"],
            BlockRows: 8, InputSeed: 83021, OrderSeed: 68917, Warmup: 8, Rounds: 41,
            BootstrapSeed: 370739, Resamples: 2000, MinimumReduction: 0.05, MaximumControlShift: 0.05 })
            throw new ArgumentException("Unexpected B7 host locality protocol.");
    }
}

public sealed record LocalityTrial(int Side, int Slabs, string Role, string OutputSha256,
    HostTimingRound[] Samples, HostArm[] Arms, bool ControlPassed, bool? PlanePassed);
public sealed record LocalityResults(bool ControlPassed, bool PrimaryPassed, bool Passed, LocalityTrial[] Trials);

public static class HostLocalityStudy
{
    private static Action[] Traversals(HostTilingKernel kernel, int n, int rows)
    {
        Action row = () => kernel.Execute(n);
        return [row, row, () => kernel.ExecuteBands(n), () => kernel.ExecuteBands(rows)];
    }

    public static IEnumerable<object> Controls()
    {
        foreach (int side in new[] {12,20})
        {
            var data = HostTilingKernel.Dense(side, 83021);
            foreach (int slabs in new[] {1,4})
            {
                var kernel = new HostTilingKernel(side, slabs, data);
                var actions = Traversals(kernel, side, 8);
                for (int label = 0; label < actions.Length; label++)
                {
                    kernel.Poison();
                    actions[label]();
                    kernel.Validate();
                    yield return new { side, slabs, label, outputSha256 = kernel.OutputSha256() };
                }
            }
        }
    }

    public static LocalityResults Run(HostLocalityProtocol protocol)
    {
        protocol.Validate();
        var rows = new List<LocalityTrial>();
        foreach (int n in protocol.Primary.Concat(protocol.Diagnostics))
        {
            var data = HostTilingKernel.Dense(n, protocol.InputSeed);
            foreach (int k in protocol.Slabs) rows.Add(Measure(n, k, data, protocol));
        }
        bool control = rows.All(x => x.ControlPassed);
        bool primary = rows.Where(x => x.Role == "primary").All(x => x.PlanePassed == true);
        return new(control, primary, control && primary, rows.ToArray());
    }

    private static LocalityTrial Measure(int n, int k, double[] data, HostLocalityProtocol p)
    {
        var kernel = new HostTilingKernel(n, k, data);
        var actions = Traversals(kernel, n, p.BlockRows);
        foreach (var run in actions)
            for (int i = 0; i < p.Warmup; i++)
            {
                kernel.Poison();
                run();
                kernel.Validate();
            }

        var rng = new Random(p.OrderSeed + 10*n + k);
        int[] order = Enumerable.Range(0, actions.Length).ToArray();
        var samples = new HostTimingRound[p.Rounds];
        for (int i = 0; i < samples.Length; i++)
        {
            rng.Shuffle(order);
            var ticks = new long[actions.Length];
            foreach (int label in order)
            {
                var run = actions[label];
                kernel.Poison();
                long start = Stopwatch.GetTimestamp();
                run();
                long elapsed = Stopwatch.GetTimestamp() - start;
                if (elapsed < 1) throw new InvalidOperationException("Insufficient timer resolution.");
                kernel.Validate();
                ticks[label] = elapsed;
            }
            samples[i] = new(order.ToArray(), ticks);
        }
        var arms = p.Labels.Select((label, i) => new HostArm(label, n,
            Samples.From(samples.Select(s => s.Ticks[i] * 1e9 / Stopwatch.Frequency).ToArray()).Median,
            i == 0 ? null : PairedTiming.Contrast(samples, i, p.BootstrapSeed, p.Resamples))).ToArray();
        bool control = Math.Abs(arms[1].Reduction!.Median) <= p.MaximumControlShift;
        bool primary = p.Primary.Contains(n);
        var plane = arms[2].Reduction!;
        bool? passed = primary ? plane.Median >= p.MinimumReduction && plane.Lower95 > 0 : null;
        return new(n, k, primary ? "primary" : "diagnostic", kernel.OutputSha256(), samples, arms, control, passed);
    }
}
