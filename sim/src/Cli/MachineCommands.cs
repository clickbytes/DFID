using DFID.Sim.Machine;
using DFID.Sim.Simulation;
using static DFID.Sim.Cli.Files;

namespace DFID.Sim.Cli;

internal static class MachineCommands
{
    public const string Usage = "dfid machine trace SIDE SEED | dfid machine replay TRACE PROFILE | dfid machine placement TRACE PROTOCOL";

    public static void Run(string[] args)
    {
        switch (args)
        {
            case ["machine", "trace", var size, var seed]:
                int side = int.Parse(size);
                var batches = SheetCounters.Record(side, int.Parse(seed));
                var tiles = batches.Select((batch, id) => new Tile(id, batch.ReadBytes, batch.Operations,
                    batch.WriteBytes, id == side ? Enumerable.Range(0, side).ToArray() : [])).ToArray();
                Console.WriteLine(Json(new MachineTrace(MachineTrace.Version, tiles)));
                break;
            case ["machine", "placement", var source, var protocol]:
                var study = new PlacementStudy(Read<PlacementProtocol>(protocol));
                Console.WriteLine(Json(study.Run(Read<MachineTrace>(source))));
                break;
            case ["machine", "replay", var file, var profile]:
                var replay = new BoundedReplay(Read<BoundedProfile>(profile));
                Console.WriteLine(Json(replay.Run(Read<MachineTrace>(file))));
                break;
            default: throw new ArgumentException(Usage);
        }
    }
}
