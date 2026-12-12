using DFID.Sim.Application;
using static DFID.Sim.Cli.Files;

namespace DFID.Sim.Cli;

internal static class ExperimentCommands
{
    public const string Usage = """
        dfid experiment run [--universe SCENE] [--grid 16|32|64|128] [--distance 1000ly]
            [--noise 0.05] [--missing 0] [--machine cpu-reference|gpu-model|local-model]
            [--repetitions 1] [--seed 42] [--reception-year 0] [--output results]
        Scenes: uniform, gaussian-cloud, filaments, overlapping-clouds, moving-cloud, multi-component
        dfid experiment compare [--universe SCENE|all] [--grid 16|32|64|128|256] [--distance 1000ly]
            [--reference-sd 0.05] [--setup 0] [--read-fraction 0] [--budget 1]
            [--seed 42] [--reception-year 0] [--bank-bytes 65536] [--output results]
        dfid experiment planes CONFIG NEW_DIRECTORY
        dfid experiment sparse OBSERVATIONS
        dfid experiment allocation REFERENCE_SD SETUP READ_FRACTION BUDGET
        dfid experiment global PROTOCOL NEW_DIRECTORY
        dfid experiment curve PROTOCOL NEW_DIRECTORY
        dfid experiment resolution --output NEW_DIRECTORY
        dfid experiment noise --output NEW_DIRECTORY
        dfid experiment overlap --output NEW_DIRECTORY
        dfid experiment stratified-coverage --output NEW_DIRECTORY
        dfid experiment epoch-uncertainty --output NEW_DIRECTORY
        dfid experiment cost-frontier --output NEW_DIRECTORY
        dfid experiment scene-transfer --output NEW_DIRECTORY
        dfid experiment budget PROTOCOL NEW_DIRECTORY
        dfid experiment host-locality PROTOCOL
        dfid experiment host-locality-check
        dfid experiment host-tiling PROTOCOL
        dfid experiment host-tiling-check
        dfid experiment tiling PROTOCOL
        dfid experiment placement PROTOCOL
        dfid experiment infer OBSERVATIONS
        dfid experiment matrix --output NEW_DIRECTORY
        dfid experiment coverage PROTOCOL NEW_DIRECTORY
        """;

    public static void Run(string[] args)
    {
        switch (args)
        {
            case ["experiment","resolution","--output",var output]: ResolutionCommand.Run(output); break;
            case ["experiment","noise","--output",var noiseOutput]: NoiseCommand.Run(noiseOutput); break;
            case ["experiment","overlap","--output",var overlapOutput]: OverlapCommand.Run(overlapOutput); break;
            case ["experiment","stratified-coverage","--output",var coverageOutput]: StratifiedCoverageCommand.Run(coverageOutput); break;
            case ["experiment","epoch-uncertainty","--output",var epochOutput]: EpochCommand.Run(epochOutput); break;
            case ["experiment","cost-frontier","--output",var costOutput]: CostFrontierCommand.Run(costOutput); break;
            case ["experiment","scene-transfer","--output",var transferOutput]: TransferCommand.Run(transferOutput); break;
            case ["experiment","compare", .. var comparison]: ComparisonCommand.Run(comparison); break;
            case ["experiment","planes", var settings, var planeDir]: PlaneCommand.Run(settings, planeDir); break;
            case ["experiment","sparse", var readings]: Sparse(readings); break;
            case ["experiment","allocation", var sd, var setup, var fraction, var budget]:
                DepthBudgetCommand.Preview(sd, setup, fraction, budget); break;
            case ["experiment","global", var globalSource, var globalResult]: GlobalCalibrationCommand.Run(globalSource, globalResult); break;
            case ["experiment","curve", var curveFile, var curveDir]: BudgetCurveCommand.Run(curveFile, curveDir); break;
            case ["experiment","budget", var source, var folder]:
                DepthBudgetCommand.Run(source, folder); break;
            case ["experiment","host-locality", var locality]: HostLocalityCommand.Run(locality); break;
            case ["experiment","host-locality-check"]: HostLocalityCommand.Check(); break;
            case ["experiment","host-tiling", var hostFile]: HostTilingCommand.Run(hostFile); break;
            case ["experiment","host-tiling-check"]: HostTilingCommand.Check(); break;
            case ["experiment","tiling", var tiling]: TilingExperiment.Run(tiling); break;
            case ["experiment","placement",var placementPath]: PlacementExperiment.Run(placementPath); break;
            case ["experiment","--help"]: Console.WriteLine(Usage); break;
            case ["experiment","run", .. var flags]:
                var (request, directory) = VolumeOptions.Parse(flags);
                RunDirectory.Stage(directory, path => Execute(path, request));
                Console.WriteLine(Json(new {directory, request.Repetitions}));
                break;
            case ["experiment","infer", var file]:
                var inputs = Read<VolumeReadings>(file);
                var (column, slabs) = inputs.Reconstruct();
                var (reconstruction, uncertainty) = VolumeArtifacts.Format(inputs,column,slabs);
                Console.WriteLine(Json(new {reconstruction, uncertainty}));
                break;
            case ["experiment","coverage",var protocol,var destination]:
                RunDirectory.Stage(destination, path => CoverageCommand.Run(protocol, path));
                Console.WriteLine(Json(new {directory = destination}));
                break;
            case ["experiment","matrix","--output",var target]:
                RunDirectory.Stage(target, VolumeMatrix.Execute);
                Console.WriteLine(Json(new {directory = target}));
                break;
            default: throw new ArgumentException(Usage);
        }
    }

    private static void Sparse(string file)
    {
        var input = Read<VolumeReadings>(file);
        if (input.Schema != "dfid-volume-readings/1" || !VolumeStudy.Sizes.Contains(input.Side))
            throw new ArgumentException("Expected volume readings v1 at a supported resolution.");
        var one = SparseInference.Infer(input.Side, 1, input.Columns, input.NoiseSd);
        var four = SparseInference.Infer(input.Side, 4, input.Slabs, input.NoiseSd);
        var (reconstruction, uncertainty) = VolumeArtifacts.Format(input, one.Estimate, four.Estimate);
        Console.WriteLine(Json(new
        {
            schema = "dfid-sparse-fit/1", estimator = "plug-in uniform mixture", reconstruction, uncertainty,
            column = new { one.Weight, one.Iterations }, slabs = new { four.Weight, four.Iterations }
        }));
    }

    private static void Execute(string path, VolumeOptions request)
    {
        var output = new RunDirectory(path);
        var trials = new List<TrialTimes>();
        var summary = new List<VolumeComparison>();
        for (int i = 0; i < request.Repetitions; i++)
        {
            var options = request with { Seed = request.Seed + i, Repetitions = 1 };
            string folder = i == 0 ? path : Directory.CreateDirectory(Path.Combine(path, $"repeat-{i+1:D3}")).FullName;
            var run = VolumeExperiment.Run(options);
            VolumeArtifacts.Save(folder, options, run);
            trials.Add(run.Times);
            summary.Add(run.Metrics);
        }
        var trace = VolumeReplay.Run(request.Grid, request.Machine);
        output.Save("experiment", new { schema = "dfid-volume-run/1", synthetic = true, request, provenance = VolumeProvenance.Capture(),
            seedRule = "base plus zero-based trial index", supportLy = 1, observations = "one and four depth averages" });
        output.Save("machine-trace", new { scope = "virtual float64 projection only", trace,
            memoryControl = VolumeExperiment.CacheControl(request.Grid) });
        output.Save("performance", VolumeExperiment.ResourceSnapshot(trials));
        output.Save("scores", summary);
        string Metric(double? value) => value?.ToString("G6", System.Globalization.CultureInfo.InvariantCulture) ?? "UNKNOWN";
        var lines = new List<string>
        {
            "# Synthetic volume experiment", "",
            $"Scene {request.Universe}, side {request.Grid}, noise SD {Metric(request.Noise)}. See experiment.json for the full input.",
            "One average and four separate depth averages receive the same noise SD per reading. " +
            "The extra readings are hypothetical. The estimator receives only observations.json.", "",
            "| Seed | Column voxel RMSE | Four-slab voxel RMSE | Gain | Four-slab posterior coverage | Supported fraction |",
            "|---|---:|---:|---:|---:|---:|"
        };
        for (int i = 0; i < summary.Count; i++)
        {
            var r = summary[i];
            lines.Add($"| {request.Seed+i} | {Metric(r.Column.VoxelRmse)} | {Metric(r.Slabs.VoxelRmse)} | " +
                $"{Metric(r.VoxelRmseGain)} | {Metric(r.Slabs.SlabCoverage95)} | {Metric(r.Slabs.SupportedFraction)} |");
        }
        lines.AddRange(["", $"Nullity per complete sightline is {request.Grid-1} or {request.Grid-4}. " +
            "Within-slab arrangements remain unresolved. Coverage refers to slab means. " +
            "A gain is withheld if either method has missing support.", "",
            $"Illustrative {request.Machine} projection times are {trace.Column.ElapsedNs} and {trace.Slabs.ElapsedNs} virtual ns. " +
            "See performance.json for host measurements. No device ranking is supported."]);
        File.WriteAllLines(Path.Combine(path, "REPORT.md"), lines);
        VolumeArtifacts.Seal(path);
    }
}
