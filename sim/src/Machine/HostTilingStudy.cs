using System.Diagnostics;

namespace DFID.Sim.Machine;

public sealed record HostTilingProtocol(string Schema, int Control, int[] Primary, int[] Diagnostics,
    int[] Slabs, int BankWorkingBytes, int BlockBytes, int MetadataPerBlock, int InputSeed, int OrderSeed,
    int Warmup, int Rounds, int BootstrapSeed, int Resamples, double MinimumReduction, double MaximumControlShift)
{
    internal void Validate()
    {
        if (this is not { Schema: "dfid-host-tiling/1", Control: 64, Primary: [88,160,192,224],
            Diagnostics: [128,256], Slabs: [1,4], BankWorkingBytes: 65536, BlockBytes: 256,
            MetadataPerBlock: 32, InputSeed: 73019, OrderSeed: 58913, Warmup: 8, Rounds: 41,
            BootstrapSeed: 270733, Resamples: 2000, MinimumReduction: 0.05, MaximumControlShift: 0.05 })
            throw new ArgumentException("Unexpected B4 host timing protocol.");
    }
}

public sealed record HostTimingRound(int[] Order, long[] Ticks);
public sealed record HostContrast(double Median, double Lower95, double Upper95);
public sealed record HostArm(string Label, int Width, double MedianNs, HostContrast? Reduction);
public sealed record HostTrial(int Side, int Slabs, string Role, string OutputSha256,
    HostTimingRound[] Samples, HostArm[] Arms, bool? Passed);
public sealed record HostResults(bool ControlPassed, bool PrimaryPassed, bool Passed, HostTrial[] Trials);

public static class HostTilingStudy
{
    public static IEnumerable<object> Controls()
    {
        foreach (int side in new[] {16,32})
        {
            var data = HostTilingKernel.Dense(side, 73019);
            foreach (int slabs in new[] {1,4})
            {
                var kernel = new HostTilingKernel(side, slabs, data);
                foreach (int width in new[] {side,3,5})
                {
                    kernel.Poison();
                    kernel.Execute(width);
                    kernel.Validate();
                    yield return new { side, slabs, width, outputSha256 = kernel.OutputSha256() };
                }
            }
        }
    }

    public static HostResults Run(HostTilingProtocol protocol)
    {
        protocol.Validate();
        var rows = new List<HostTrial>();
        foreach (int n in new[] {protocol.Control}.Concat(protocol.Primary).Concat(protocol.Diagnostics))
        {
            var data = HostTilingKernel.Dense(n, protocol.InputSeed);
            foreach (int k in protocol.Slabs) rows.Add(Measure(n, k, data, protocol));
        }
        bool control = rows.Where(x => x.Role == "control").All(x => x.Passed == true);
        bool primary = rows.Where(x => x.Role == "primary").All(x => x.Passed == true);
        return new(control, primary, control && primary, rows.ToArray());
    }

    private static HostTrial Measure(int n, int k, double[] data, HostTilingProtocol p)
    {
        var kernel = new HostTilingKernel(n, k, data);
        int width = TilePlan.MaxFit(n, k, p.BankWorkingBytes, p.BlockBytes, p.MetadataPerBlock);
        if (width <= 0) throw new InvalidOperationException("No column fits the B4 working budget.");
        int[] widths = [n, width, Math.Max(1, width/2)];
        string[] labels = ["full", "fit", "half"];
        foreach (int w in widths)
            for (int i = 0; i < p.Warmup; i++)
            {
                kernel.Poison();
                kernel.Execute(w);
                kernel.Validate();
            }

        var rng = new Random(p.OrderSeed + 10*n + k);
        int[] order = [0,1,2];
        var samples = new HostTimingRound[p.Rounds];
        for (int i = 0; i < samples.Length; i++)
        {
            rng.Shuffle(order);
            var ticks = new long[3];
            foreach (int label in order)
            {
                int w = widths[label];
                kernel.Poison();
                long start = Stopwatch.GetTimestamp();
                kernel.Execute(w);
                long elapsed = Stopwatch.GetTimestamp() - start;
                if (elapsed < 1) throw new InvalidOperationException("Insufficient timer resolution.");
                kernel.Validate();
                ticks[label] = elapsed;
            }
            samples[i] = new(order.ToArray(), ticks);
        }
        var arms = labels.Select((label, i) => new HostArm(label, widths[i],
            Samples.From(samples.Select(s => s.Ticks[i] * 1e9 / Stopwatch.Frequency).ToArray()).Median,
            i == 0 ? null : PairedTiming.Contrast(samples, i, p.BootstrapSeed, p.Resamples))).ToArray();
        var fit = arms[1].Reduction!;
        string role = n == p.Control ? "control" : p.Primary.Contains(n) ? "primary" : "diagnostic";
        bool? passed = role switch
        {
            "control" => Math.Abs(fit.Median) <= p.MaximumControlShift,
            "primary" => fit.Median >= p.MinimumReduction && fit.Lower95 > 0,
            _ => null
        };
        return new(n, k, role, kernel.OutputSha256(), samples, arms, passed);
    }
}

internal static class PairedTiming
{
    internal static HostContrast Contrast(HostTimingRound[] samples, int label, int seed, int count)
    {
        var gains = samples.Select(s => 1d - (double)s.Ticks[label]/s.Ticks[0]).ToArray();
        var rng = new Random(seed);
        var resampled = new double[gains.Length];
        var medians = new double[count];
        for (int i = 0; i < medians.Length; i++)
        {
            for (int j = 0; j < resampled.Length; j++) resampled[j] = gains[rng.Next(gains.Length)];
            Array.Sort(resampled);
            medians[i] = resampled[resampled.Length/2];
        }
        Array.Sort(medians);
        double Quantile(double q)
        {
            double at = q * (medians.Length - 1);
            int index = (int)at;
            return medians[index] + (at-index)*(medians[index+1]-medians[index]);
        }
        Array.Sort(gains);
        return new(gains[gains.Length/2], Quantile(.025), Quantile(.975));
    }
}
