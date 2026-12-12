using DFID.Sim.Application;
using DFID.Sim.Machine;
using System.Text;

namespace DFID.Sim.Cli;

// Combine two independent experiments. A placement assumption cannot alter a scientific input.
internal static class ComparisonCommand
{
    internal static void Run(string[] args)
    {
        var flags = new ExperimentOptions(args);
        string scene = flags.Take("universe", "gaussian-cloud");
        var p = new PlaneSettings("dfid-planes/1", flags.Int("grid", "64"),
            scene == "all" ? VolumeStudy.Scenes.ToArray() : [scene],
            flags.Int("seed", "42"), flags.Distance(), flags.Number("reception-year", "0"),
            flags.Number("reference-sd", "0.05"), flags.Number("setup", "0"),
            flags.Number("read-fraction", "0"), flags.Number("budget", "1"));
        p.Validate();
        int bankBytes = flags.Int("bank-bytes", "65536");
        string destination = flags.Output();
        using var embedded = typeof(ComparisonCommand).Assembly.GetManifestResourceStream("placement-v1.json")
            ?? throw new InvalidOperationException("Missing placement reference.");
        using var reader = new StreamReader(embedded);
        var spec = Files.Parse<PlacementProtocol>(Encoding.UTF8.GetBytes(reader.ReadToEnd()))
            with { BankWorkingBytes = bankBytes };
        if (bankBytes <= 0) throw new ArgumentException("Expected a positive bank budget.");
        RunDirectory.Stage(destination, folder =>
        {
            var raw = Encoding.UTF8.GetBytes(Files.Json(p));
            File.WriteAllBytes(Path.Combine(folder, "config.json"), raw);
            PlaneCommand.Export(raw, folder);
            var placements = new[] {1,4}.Select(k => ProjectionTiling.Compare(p.Side, k, spec)).ToArray();
            var output = new RunDirectory(folder);
            output.Save("placement", new
            {
                schema = "dfid-comparison-placement/1", protocol = spec, placements,
                scope = "logical mean projection per scene. Uncalibrated. No hardware ranking.",
                hardwareRanking = (string?)null
            });
            File.AppendAllLines(Path.Combine(folder, "REPORT.md"), Describe(p, placements));
            VolumeArtifacts.Seal(folder);
        });
        Console.WriteLine(Files.Json(new { directory = destination, report = Path.Combine(destination, "REPORT.md") }));
    }

    private static IEnumerable<string> Describe(PlaneSettings p, TilingComparison[] placements)
    {
        var model = new ObservationBudget(p.ReferenceSd, p.SetupPerReading, p.ReadVarianceFraction);
        var a = model.Allocate(1, p.BudgetPerRay);
        var b = model.Allocate(4, p.BudgetPerRay);
        yield return "";
        yield return "## Measurement cost";
        yield return "";
        yield return FormattableString.Invariant($"At budget {p.BudgetPerRay:G6} per ray, one reading has SD {a.NoiseSd:G6}. Each of four readings has SD {b.NoiseSd:G6}. Their average has SD {b.ColumnEquivalentSd:G6}.");
        yield return FormattableString.Invariant($"Matching the precision of the single reading would require budget {model.RequiredBudget(4, a.NoiseSd):G6} for four. Costs are dimensionless.");
        yield return "";
        yield return "## Virtual placement";
        yield return "";
        yield return "| K | Bank bytes | Fitting width | Selected tiles | Fallback tiles | Link bytes saved | Reduction (virtual ns) |";
        yield return "|---:|---:|---:|---:|---:|---:|---:|";
        foreach (var t in placements)
        {
            var chosen = t.Candidates.Single(x => x.Width == t.SelectedWidth);
            int fallback = chosen.Runs.Single(x => x.Policy == "adaptive").FallbackTiles;
            yield return $"| {t.Slabs} | {t.BankWorkingBytes} | {t.MaxFitWidth} | {chosen.Tiles} | {fallback} | {t.LinkBytesSaved} | {t.ReductionNs} |";
        }
        yield return "";
        yield return "Width zero means no column fits. Negative savings mean extra cost relative to whole-row adaptive placement. Host performance.json ends before virtual replay. No hardware ranking is supported.";
    }
}
