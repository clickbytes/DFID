using DFID.Sim.Application;

namespace DFID.Sim.Cli;

internal record VolumeOptions(string Universe, int Grid, double DistanceLy, double Noise, double Missing,
    string Machine, int Repetitions, int Seed, double ReceptionYear)
{
    public static (VolumeOptions Request, string Output) Parse(string[] args)
    {
        var options = new ExperimentOptions(args);
        var request = new VolumeOptions(options.Take("universe", "gaussian-cloud"), options.Int("grid", "64"),
            options.Distance(), options.Number("noise", "0.05"), options.Number("missing", "0"),
            options.Take("machine", "cpu-reference"), options.Int("repetitions", "1"), options.Int("seed", "42"),
            options.Number("reception-year", "0"));
        string output = options.Output();
        request.Validate();
        return (request, output);
    }

    private void Validate()
    {
        if (!VolumeStudy.Scenes.Contains(Universe) || Grid is not (16 or 32 or 64 or 128) ||
            !(DistanceLy > .5 && double.IsFinite(ReceptionYear - DistanceLy) &&
              Noise is >= 0 and <= 1 && Missing is >= 0 and <= 1) ||
            Repetitions is < 1 or > 100 || Seed > int.MaxValue - (Repetitions - 1))
            throw new ArgumentException("Unsupported scene, resolution, units, noise, missing fraction or repetition range.");
        _ = VolumeReplay.Profile(Machine);
    }
}
