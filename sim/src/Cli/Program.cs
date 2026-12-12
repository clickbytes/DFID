using System.Text.Json;
using DFID.Sim.Core;
using DFID.Sim.Application;
using DFID.Sim.Simulation;
using DFID.Sim.Machine;
using static DFID.Sim.Cli.Files;

const string usage = """
dfid geometry --scenario FILE --format json
dfid observe SIDE SEED near|far image|probe NEW_DIRECTORY
dfid reconstruct OBSERVATION
dfid evaluate TRUTH ESTIMATE
dfid replay TRACE MACHINE serial|des
dfid calibrate PROTOCOL
""";

try
{
    switch (args)
    {
        case ["machine", ..]: DFID.Sim.Cli.MachineCommands.Run(args); break;
        case ["--help"]: Console.WriteLine(usage); break;
        case ["calibrate", var protocol]: DFID.Sim.Cli.CalibrationCommand.Run(protocol); break;
        case ["instrument", var settings, var target]: DFID.Sim.Cli.InstrumentCommands.Run(settings, target); break;
        case ["geometry", "--scenario", var path, "--format", "json"]:
            Console.WriteLine(Json(new CalculateGeometry(StaticAlignedGeometry.Calculate).Run(Scenario(path))));
            break;
        case ["observe", var size, var seed, var sheet, "image" or "probe", var dir]:
            var run = new Observe(new SheetProjector()).Run(int.Parse(size), int.Parse(seed), sheet, args[4] == "probe");
            Save(dir, run.Data, run.Trace, sheet, int.Parse(seed));
            Console.WriteLine(Json(new { directory = dir, synthetic = true }));
            break;
        case ["reconstruct", var input]:
            Console.WriteLine(Json(BlindInference.Run(Read<Observation>(input))));
            break;
        case ["evaluate", var truth, var estimate]:
            Console.WriteLine(Json(new { correct = Evaluation.Correct(Read<string>(truth), Read<Estimate>(estimate)) }));
            break;
        case ["replay", var trace, var profile, "serial" or "des"]:
            var machine = Read<Profile>(profile);
            var workload = Read<Workload>(trace);
            IReplay replay = new Replay(machine, args[3] == "serial");
            Console.WriteLine(Json(new { model = "uncalibrated-v1", mode = args[3], machine, workload,
                timing = replay.Run(workload) }));
            break;
        default: throw new ArgumentException(usage);
    }
    return 0;
}
catch (Exception e) when (e is ArgumentException or FormatException or JsonException or OverflowException)
{
    Console.Error.WriteLine(e.Message);
    return 2;
}
catch (Exception e)
{
    Console.Error.WriteLine(e.Message);
    return 1;
}

static void Save(string dir, Observation observation, Workload trace, string sheet, int seed)
{
    if (Directory.Exists(dir)) throw new ArgumentException("Choose a new output directory.");
    string target = Path.TrimEndingDirectorySeparator(Path.GetFullPath(dir));
    string temp = target + "." + Guid.NewGuid().ToString("N");
    Directory.CreateDirectory(temp);
    try
    {
        void Write<T>(string name, T data) => File.WriteAllText(Path.Combine(temp, name + ".json"), Json(data));
        Write("truth", sheet);
        Write("observation", observation);
        Write("trace", trace);
        Write("manifest", new { model = "static-sheet-v1", seed, observation.Side,
            probe = observation.NearColumnSum.HasValue, runtime = Environment.Version.ToString() });
        Directory.Move(temp, target);
    }
    finally { if (Directory.Exists(temp)) Directory.Delete(temp, true); }
}
