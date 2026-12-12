using DFID.Sim.Application;
using DFID.Sim.Simulation;
using System.Security.Cryptography;

namespace DFID.Sim.Cli;

internal static class CoverageCommand
{
    private const string Digest = "8740f7320d8ca5744e91e2b7b42b42655ae4e37e0c0a98c6ac3b08e966fe902a";

    public static void Run(string file, string path)
    {
        var bytes = File.ReadAllBytes(file);
        if (Convert.ToHexStringLower(SHA256.HashData(bytes)) != Digest)
            throw new ArgumentException("Use the frozen volume coverage v1 protocol.");
        var p = Files.Parse<CoverageProtocol>(bytes);
        var rows = new List<CoverageCase>();
        foreach (int seed in Enumerable.Range(p.FirstSeed,p.Count))
        foreach (var scene in p.Scenes)
        {
            var truth = VolumeGenerator.Generate(scene,p.Side,seed,p.DistanceLy,p.ReceptionYear);
            void Measure(string name,int slabs,double sd)
            {
                var readings = VolumeGenerator.Observe(truth,p.Side,slabs,seed,sd,0);
                var estimate = VolumeInference.Infer(p.Side,slabs,readings,sd);
                rows.Add(CoverageAudit.Score(seed,scene,name,p.Side,slabs,sd,truth,readings,estimate));
            }
            Measure("column",1,p.Sd);
            Measure("four",4,p.Sd);
            Measure("matched",4,p.Sd*2);
        }
        var conditions = CoverageAudit.Evaluate(p, rows.ToArray());
        var output = new RunDirectory(path);
        output.Save("experiment",new {protocol = p, protocolSha256 = Digest, provenance = VolumeProvenance.Capture()});
        output.Save("scores",rows);
        output.Save("validation",new {passed = conditions.All(c => c.Passed), conditions});
        var lines = new List<string>
        {
            "# Follow-up on measurement uncertainty", "",
            "All six synthetic scenes contribute to coverage. Empty confidence sets count as failures. " +
            "The RMSE contrast uses the five structured scenes and resamples whole seeds.", "",
            "| Condition | SD | Posterior coverage | Confidence coverage | Empty fraction | Screen |",
            "|---|---:|---:|---:|---:|---|"
        };
        foreach (var c in conditions)
            lines.Add(FormattableString.Invariant($"| {c.Condition} | {c.Sd:F2} | {c.All.PosteriorCoverage:P2} | {c.All.ConfidenceCoverage:P2} | {c.All.EmptyFraction:P2} | {c.Passed} |"));
        lines.AddRange(["","## Paired voxel RMSE reduction relative to a single column",""]);
        foreach (var c in conditions)
            if (c.StructuredGain is CoverageGain g)
                lines.Add(FormattableString.Invariant($"- {c.Condition} gives {g.Mean:F6} with 95% interval [{g.Lower95:F6}, {g.Upper95:F6}]."));
        lines.AddRange(["", "Matched precision doubles SD for each of four readings. Their average has the original column variance. " +
            "The extra measurements are idealized. This is a separate sensitivity study. " +
            "Confidence sets address scalar means under known Gaussian noise. They do not identify individual voxels."]);
        File.WriteAllLines(Path.Combine(path,"REPORT.md"),lines);
        VolumeArtifacts.Seal(path);
    }
}
