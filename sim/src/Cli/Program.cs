using System.Reflection;
using System.Text.Json;
using System.Globalization;
using DFID.Sim.Cli;
using DFID.Sim.Core;
using DFID.Sim.Application;
using DFID.Sim.Simulation;
using DFID.Sim.Machine;
using static DFID.Sim.Cli.Files;

const string usage = """
dfid --version
dfid geometry --scenario FILE --format json
dfid observe SIDE SEED near|far image|probe NEW_DIRECTORY
dfid noisy SIDE SEED near|far NOISE_SEED SD NEW_DIRECTORY
dfid study development|holdout PROTOCOL NEW_DIRECTORY
dfid reconstruct OBSERVATION
dfid evaluate TRUTH ESTIMATE
dfid replay TRACE MACHINE serial|des
dfid calibrate PROTOCOL
dfid machine trace SIDE SEED
dfid machine replay TRACE PROFILE
dfid machine placement TRACE PROTOCOL
dfid archive audit MANIFEST APPROVALS
dfid archive replay MANIFEST APPROVALS PAIRS
dfid instrument SETTINGS NEW_DIRECTORY
dfid cpu-stream STREAM POLICY M06_RESULT
dfid stream STREAM POLICY PROFILE [PROFILE ...]
dfid forecast-score FILE
dfid rank-score FILE
""";

try
{
    var observe = new Observe(new SheetProjector());
    switch (args)
    {
        case ["experiment", ..]: ExperimentCommands.Run(args); break;
        case ["memory", ..]: MemoryCommands.Run(args); break;
        case ["machine", ..]: MachineCommands.Run(args); break;
        case ["--version"]: Console.WriteLine(typeof(ExperimentCommands).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0]); break;
        case ["--help"]: Console.WriteLine(usage); Console.WriteLine(MemoryCommands.Usage); Console.WriteLine(ExperimentCommands.Usage); break;
        case ["cpu-stream", var inputStream, var plan, var result]: StreamCommand.Run(inputStream, plan, [], result); break;
        case ["stream", var stream, var policy, .. var devices]: StreamCommand.Run(stream, policy, devices); break;
        case ["calibrate", var protocol]: CalibrationCommand.Run(protocol); break;
        case ["instrument", var settings, var target]: InstrumentCommands.Run(settings, target); break;
        case ["archive", ..]: ArchiveCommands.Run(args); break;
        case ["geometry", "--scenario", var path, "--format", "json"]:
            Console.WriteLine(Json(new CalculateGeometry(StaticAlignedGeometry.Calculate).Run(Scenario(path))));
            break;
        case ["observe", var size, var seed, var sheet, "image" or "probe", var dir]:
            Console.WriteLine(SheetCommands.Generate(observe, int.Parse(size), int.Parse(seed),
                sheet, args[4] == "probe", dir));
            break;
        case ["noisy", var size, var seed, var sheet, var noise, var sd, var dir]:
            int noiseSeed = int.Parse(noise);
            var probe = new GaussianProbe(new Random(noiseSeed));
            Console.WriteLine(SheetCommands.Noisy(observe, int.Parse(size), int.Parse(seed), sheet, noiseSeed,
                double.Parse(sd, NumberStyles.Float, CultureInfo.InvariantCulture), probe.Measure, dir));
            break;
        case ["study", "development" or "holdout", var protocol, var dir]:
            Console.WriteLine(StudyCommand.Run(observe, args[1], protocol, dir));
            break;
        case ["reconstruct", var input]:
            Console.WriteLine(SheetCommands.Reconstruct(input));
            break;
        case ["evaluate", var truth, var estimate]:
            Console.WriteLine(SheetCommands.Evaluate(truth, estimate));
            break;
        case ["replay", var trace, var profile, "serial" or "des"]:
            var machine = Read<Profile>(profile);
            var workload = Read<Workload>(trace);
            IReplay replay = new Replay(machine, args[3] == "serial");
            Console.WriteLine(Json(new { model = "uncalibrated-v1", mode = args[3], machine, workload,
                timing = replay.Run(workload) }));
            break;
        case ["forecast-score", var input]:
            Console.WriteLine(Json(ForecastAudit.Run(Read<ForecastInput>(input))));
            break;
        case ["rank-score", var input]:
            Console.WriteLine(Json(RankAudit.Run(Read<RankingInput>(input))));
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
