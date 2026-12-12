using System.Runtime.InteropServices;
using System.Text;
using System.Security.Cryptography;
using DFID.Sim.Application;
using DFID.Sim.Simulation;
using static DFID.Sim.Cli.Files;

namespace DFID.Sim.Cli;

internal static class StudyCommand
{
    private const string FrozenProtocol = "55b6aa22b1a247709c05bc03c12300c31e68fe3a0123d30c4b431b36904f5c09";

    private static string Digest(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

    public static string Run(Observe observe, string mode, string protocol, string dir)
    {
        byte[] raw = File.ReadAllBytes(protocol);
        if (Digest(raw) != FrozenProtocol) throw new ArgumentException("Expected the frozen s03-v1.json bytes.");
        var design = Parse<StudyDesign>(raw);
        bool development = mode == "development";
        var split = development ? design.Development : design.Holdout;
        var probe = new GaussianProbe(new Random(split.NoiseSeed));
        var study = new ProbeStudy(observe, probe.Measure);
        string report = "";
        RunDirectory.Create(dir, output =>
        {
            var trials = study.Run(design, split);
            var cells = StudyStatistics.Summarize(trials, split, design.Resamples);
            var primary = cells.Single(x => x.Sd == design.PrimarySd && x.Method == "probe");
            var control = cells.Single(x => x.Sd == design.PrimarySd && x.Method == "shuffled");
            int? sampleEstimate = development
                ? (int)Math.Ceiling(1.96 * 1.96 * primary.SeedVariance / Math.Pow(design.TargetHalfWidth, 2))
                : null;
            bool? passed = development ? null : primary.Lower95 > 0 && control.Lower95 <= 0;
            report = Json(new { protocol = design.Schema, mode, primarySd = design.PrimarySd, passed,
                sampleEstimate, exclusions = 0, cells });
            string rawTrials = Json(trials);
            output.SaveText("trials", rawTrials);
            output.SaveText("summary", report);
            output.Save("manifest", new
            {
                command = new[] { "dfid", "study", mode, protocol, dir },
                protocolSha256 = FrozenProtocol,
                trialsSha256 = Digest(Encoding.UTF8.GetBytes(rawTrials)),
                summarySha256 = Digest(Encoding.UTF8.GetBytes(report)),
                split, runtime = RuntimeInformation.FrameworkDescription,
                host = RuntimeInformation.RuntimeIdentifier,
                assemblies = new[] { typeof(StudyCommand), typeof(Observe), typeof(GaussianProbe), typeof(Core.Observation) }
                    .Select(t => t.Assembly).ToDictionary(a => a.GetName().Name!, a => Digest(File.ReadAllBytes(a.Location)))
            });
        });
        return report;
    }
}
